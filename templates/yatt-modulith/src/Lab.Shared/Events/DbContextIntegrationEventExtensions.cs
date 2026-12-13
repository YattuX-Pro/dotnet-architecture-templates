using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Lab.Shared.Events;

public static class DbContextIntegrationEventExtensions
{
    /// <summary>
    /// Publie un événement : il est ajouté à l'outbox du module et part avec le prochain <c>SaveChangesAsync</c>,
    /// dans la même transaction que le changement métier. Rien n'est envoyé si l'enregistrement échoue.
    /// </summary>
    public static void AddIntegrationEvent(this DbContext db, object integrationEvent, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(integrationEvent);

        var type = integrationEvent.GetType();
        db.Set<OutboxMessage>().Add(OutboxMessage.Create(
            type.FullName!,
            JsonSerializer.Serialize(integrationEvent, type, IntegrationEventSerialization.Options),
            now));
    }
}

internal static class IntegrationEventSerialization
{
    public static readonly JsonSerializerOptions Options = JsonSerializerOptions.Web;
}
