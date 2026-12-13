using Lab.Modules.Catalog.Persistence;
using Lab.Modules.Orders.Contracts;
using Lab.Shared.Events;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Catalog.IntegrationEvents;

/// <summary>
/// Quand Orders enregistre une commande, Catalog met à jour la quantité commandée de l'article.
/// Orders ne connaît pas Catalog : il publie un fait, et chaque module intéressé réagit de son côté.
/// La classe de base rend le traitement idempotent : un événement livré deux fois ne compte qu'une fois.
/// </summary>
internal sealed class OrderPlacedHandler(CatalogDbContext db, TimeProvider clock)
    : IdempotentIntegrationEventHandler<OrderPlacedIntegrationEvent, CatalogDbContext>(db, clock)
{
    protected override async Task HandleCoreAsync(
        OrderPlacedIntegrationEvent integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        // L'article a pu être supprimé depuis : on ignore l'événement plutôt que de le retenter sans fin.
        var item = await Db.Items.SingleOrDefaultAsync(item => item.Id == integrationEvent.ItemId, cancellationToken);
        item?.RecordOrder(integrationEvent.Quantity);
    }
}
