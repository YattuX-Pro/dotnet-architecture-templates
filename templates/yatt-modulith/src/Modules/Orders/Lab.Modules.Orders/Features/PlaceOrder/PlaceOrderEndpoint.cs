using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Lab.Modules.Orders.Features.PlaceOrder;

/// <summary>
/// <c>POST /orders</c> : 201 avec la commande et son adresse.
/// Réservé aux jetons qui portent le scope <c>orders:write</c> : 401 sans jeton, 403 sans le scope.
/// </summary>
internal sealed class PlaceOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/orders", async (PlaceOrderCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var order = await sender.SendAsync(command, cancellationToken);
                return TypedResults.Created($"/orders/{order.Id}", order);
            })
            .WithName("PlaceOrder")
            .WithTags("Orders")
            .RequireAuthorization(OrdersPermissions.Write)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);
}
