using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lab.Shared.Events;

/// <summary>
/// Tâche de fond qui vide l'outbox d'un module à intervalle régulier. Une instance par module.
/// Une erreur (base indisponible...) est journalisée puis retentée au passage suivant : elle n'arrête jamais l'API.
/// </summary>
internal sealed partial class OutboxProcessor<TContext>(
    IServiceScopeFactory scopes,
    IOptions<OutboxOptions> options,
    ILogger<OutboxProcessor<TContext>> logger) : BackgroundService
    where TContext : DbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(options.Value.PollingIntervalMilliseconds));
        do
        {
            try
            {
                // Tant qu'un lot est plein, il reste sans doute des messages : on enchaîne sans attendre.
                int dispatched;
                do
                {
                    await using var scope = scopes.CreateAsyncScope();
                    dispatched = await scope.ServiceProvider.GetRequiredService<OutboxDispatcher<TContext>>().DispatchPendingAsync(stoppingToken);
                }
                while (dispatched == options.Value.BatchSize && !stoppingToken.IsCancellationRequested);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogPassFailed(logger, exception, typeof(TContext).Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Lecture de l'outbox de {Context} impossible : nouvel essai au prochain passage.")]
    private static partial void LogPassFailed(ILogger logger, Exception exception, string context);
}
