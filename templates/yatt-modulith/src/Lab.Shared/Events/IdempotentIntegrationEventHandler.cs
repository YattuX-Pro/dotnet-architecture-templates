using Microsoft.EntityFrameworkCore;

namespace Lab.Shared.Events;

/// <summary>
/// Base des handlers d'événements qui modifient les données de leur module. Elle garantit qu'un événement livré
/// deux fois n'a d'effet qu'une fois : l'effet du handler et la trace dans <c>inbox_messages</c> sont enregistrés
/// dans la même transaction, et un événement déjà tracé est ignoré.
/// </summary>
/// <typeparam name="TEvent">L'événement écouté, défini dans le projet Contracts du module qui le publie.</typeparam>
/// <typeparam name="TContext">Le DbContext du module qui écoute.</typeparam>
public abstract class IdempotentIntegrationEventHandler<TEvent, TContext>(TContext db, TimeProvider clock) : IIntegrationEventHandler<TEvent>
    where TContext : DbContext
{
    protected TContext Db { get; } = db;

    public async Task HandleAsync(TEvent integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var handler = GetType().FullName!;
        var alreadyProcessed = await Db.Set<InboxMessage>()
            .AnyAsync(message => message.MessageId == context.MessageId && message.Handler == handler, cancellationToken);
        if (alreadyProcessed)
        {
            return;
        }

        // Le handler modifie ses entités sans appeler SaveChangesAsync : on enregistre tout d'un coup juste après.
        await HandleCoreAsync(integrationEvent, context, cancellationToken);
        Db.Set<InboxMessage>().Add(InboxMessage.Create(context.MessageId, handler, clock.GetUtcNow()));
        await Db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>L'effet de l'événement sur le module. N'appelez pas <c>SaveChangesAsync</c> : la base s'en charge.</summary>
    protected abstract Task HandleCoreAsync(TEvent integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken);
}
