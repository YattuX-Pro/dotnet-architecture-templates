using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Lab.Modules.Orders.Features.GetOrder;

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
