using Lab.Modules.Catalog.Contracts;
using Lab.Modules.Orders.Contracts;
using Lab.Modules.Orders.Domain;
using Lab.Modules.Orders.Persistence;
using Lab.Shared.Events;
using Lab.Shared.Exceptions;
using Lab.Shared.Messaging;

namespace Lab.Modules.Orders.Features.PlaceOrder;

// Slice « passer une commande » : elle interroge le module Catalog par son contrat (ICatalogApi),
// enregistre la commande dans le schéma du module Orders et publie OrderPlacedIntegrationEvent.
// Les deux styles de communication entre modules sont ici :
// - synchrone (ICatalogApi) quand la réponse conditionne la requête : l'article doit exister ;
// - asynchrone (événement) pour prévenir les autres modules d'un fait, sans attendre ni dépendre d'eux.

/// <summary>
/// Vérifie que l'article existe dans le catalogue (sinon <see cref="DomainException"/>, 400),
/// puis enregistre la commande avec une copie de son titre. L'événement part dans l'outbox, dans la même transaction :
/// pas de commande sans événement, pas d'événement sans commande.
/// </summary>
internal sealed class PlaceOrderHandler(OrdersDbContext db, ICatalogApi catalog, TimeProvider clock)
    : IRequestHandler<PlaceOrderCommand, PlaceOrderResponse>
{
    public async Task<PlaceOrderResponse> HandleAsync(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await catalog.GetItemAsync(request.ItemId, cancellationToken)
            ?? throw new DomainException($"L'article « {request.ItemId} » n'existe pas dans le catalogue.");

        var now = clock.GetUtcNow();
        var order = Order.Place(item.Id, item.Title, request.Quantity, now);
        db.Orders.Add(order);
        db.AddIntegrationEvent(new OrderPlacedIntegrationEvent(order.Id, order.ItemId, order.Quantity, order.PlacedAt), now);
        await db.SaveChangesAsync(cancellationToken);
        return new PlaceOrderResponse(order.Id, order.ItemId, order.ItemTitle, order.Quantity, order.PlacedAt);
    }
}
