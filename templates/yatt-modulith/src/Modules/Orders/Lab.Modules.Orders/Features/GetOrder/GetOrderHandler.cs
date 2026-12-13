using Lab.Modules.Orders.Domain;
using Lab.Modules.Orders.Persistence;
using Lab.Shared.Exceptions;
using Lab.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Orders.Features.GetOrder;

/// <summary>Lit la commande sans suivi des modifications. Introuvable : <see cref="NotFoundException"/> (404).</summary>
internal sealed class GetOrderHandler(OrdersDbContext db) : IRequestHandler<GetOrderQuery, GetOrderResponse>
{
    public async Task<GetOrderResponse> HandleAsync(GetOrderQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await db.Orders
                .AsNoTracking()
                .Where(order => order.Id == request.Id)
                .Select(order => new GetOrderResponse(order.Id, order.ItemId, order.ItemTitle, order.Quantity, order.PlacedAt))
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.Id);
    }
}
