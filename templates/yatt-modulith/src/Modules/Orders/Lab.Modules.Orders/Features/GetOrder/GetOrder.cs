using Lab.Modules.Orders.Domain;
using Lab.Modules.Orders.Persistence;
using Lab.Shared.Endpoints;
using Lab.Shared.Exceptions;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Orders.Features.GetOrder;

/// <summary>Identifiant lu dans la route de <c>GET /orders/{id}</c>.</summary>
internal sealed record GetOrderQuery(Guid Id) : IRequest<GetOrderResponse>;

/// <summary>La commande demandée.</summary>
internal sealed record GetOrderResponse(Guid Id, Guid ItemId, string ItemTitle, int Quantity, DateTimeOffset PlacedAt);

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

/// <summary><c>GET /orders/{id}</c> : 200 avec la commande, ou 404 ProblemDetails.</summary>
internal sealed class GetOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/orders/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.SendAsync(new GetOrderQuery(id), cancellationToken)))
            .WithName("GetOrder")
            .WithTags("Orders")
            .ProducesProblem(StatusCodes.Status404NotFound);
}
