using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lab.Shared.Events;

/// <summary>
/// Livre un lot d'événements en attente dans l'outbox d'un module à tous leurs handlers.
/// <list type="bullet">
/// <item>Les messages sont verrouillés avec <c>FOR UPDATE SKIP LOCKED</c> : plusieurs instances de l'API peuvent tourner
/// en même temps sans livrer deux fois le même message en parallèle.</item>
/// <item>Chaque message est livré dans son propre scope d'injection : ses handlers ont leurs propres DbContext.</item>
/// <item>Un échec incrémente le compteur de tentatives et garde l'erreur ; le message est retenté au passage suivant,
/// jusqu'à <see cref="OutboxOptions.MaxAttempts"/>.</item>
/// </list>
/// </summary>
public sealed partial class OutboxDispatcher<TContext>(
    TContext db,
    IServiceScopeFactory scopes,
    IntegrationEventTypeRegistry registry,
    IOptions<OutboxOptions> options,
    TimeProvider clock,
    ILogger<OutboxDispatcher<TContext>> logger)
    where TContext : DbContext
{
    private static readonly ConcurrentDictionary<Type, Func<IServiceProvider, object, IntegrationEventContext, CancellationToken, Task>> Invokers = new();

    private static readonly MethodInfo InvokeHandlersMethod =
        typeof(OutboxDispatcher<TContext>).GetMethod(nameof(InvokeHandlersAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>Livre au plus <see cref="OutboxOptions.BatchSize"/> messages et renvoie le nombre de messages lus.</summary>
    public Task<int> DispatchPendingAsync(CancellationToken cancellationToken)
    {
        // Avec EnableRetryOnFailure, une transaction ouverte à la main doit passer par la stratégie d'exécution.
        var strategy = db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(DispatchBatchAsync, cancellationToken);
    }

    private async Task<int> DispatchBatchAsync(CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var messages = await db.Set<OutboxMessage>()
            .FromSqlRaw(PendingMessagesSql(), options.Value.MaxAttempts, options.Value.BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            await DispatchAsync(message, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return messages.Count;
    }

    private async Task DispatchAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var eventType = registry.Find(message.Type);
        if (eventType is null)
        {
            // Aucun module n'écoute cet événement : rien à livrer.
            message.MarkProcessed(clock.GetUtcNow());
            return;
        }

        using var activity = IntegrationEventDiagnostics.Source.StartActivity($"deliver {eventType.Name}", ActivityKind.Consumer);
        activity?.SetTag("messaging.message.id", message.Id);
        activity?.SetTag("messaging.destination.name", eventType.FullName);

        try
        {
            var integrationEvent = JsonSerializer.Deserialize(message.Content, eventType, IntegrationEventSerialization.Options)
                ?? throw new InvalidOperationException($"Le contenu du message {message.Id} est vide.");
            var invoke = Invokers.GetOrAdd(eventType, CreateInvoker);

            await using var scope = scopes.CreateAsyncScope();
            await invoke(scope.ServiceProvider, integrationEvent, new IntegrationEventContext(message.Id, message.OccurredAt), cancellationToken);

            message.MarkProcessed(clock.GetUtcNow());
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            message.MarkFailed(exception);
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            if (message.Attempts >= options.Value.MaxAttempts)
            {
                LogAbandoned(logger, exception, message.Id, message.Type, message.Attempts);
            }
            else
            {
                LogFailed(logger, exception, message.Id, message.Type, message.Attempts);
            }
        }
    }

    // Le schéma vient du modèle EF Core du module, jamais d'une saisie : la concaténation est sûre ici.
    private string PendingMessagesSql()
    {
        var entity = db.Model.FindEntityType(typeof(OutboxMessage))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        return "SELECT * FROM " + table
            + " WHERE \"ProcessedAt\" IS NULL AND \"Attempts\" < {0}"
            + " ORDER BY \"OccurredAt\" LIMIT {1} FOR UPDATE SKIP LOCKED";
    }

    private static Func<IServiceProvider, object, IntegrationEventContext, CancellationToken, Task> CreateInvoker(Type eventType) =>
        InvokeHandlersMethod.MakeGenericMethod(eventType)
            .CreateDelegate<Func<IServiceProvider, object, IntegrationEventContext, CancellationToken, Task>>();

    private static async Task InvokeHandlersAsync<TEvent>(
        IServiceProvider services, object integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken)
    {
        foreach (var handler in services.GetServices<IIntegrationEventHandler<TEvent>>())
        {
            await handler.HandleAsync((TEvent)integrationEvent, context, cancellationToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Échec de livraison du message {MessageId} ({MessageType}), tentative {Attempts} : nouvel essai au prochain passage.")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid messageId, string messageType, int attempts);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} ({MessageType}) abandonné après {Attempts} tentatives : il reste dans l'outbox avec son erreur.")]
    private static partial void LogAbandoned(ILogger logger, Exception exception, Guid messageId, string messageType, int attempts);
}
