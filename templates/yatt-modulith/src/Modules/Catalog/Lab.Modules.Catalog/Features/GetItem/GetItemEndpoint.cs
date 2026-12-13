using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Lab.Modules.Catalog.Features.GetItem;

/// <summary><c>GET /catalog/items/{id}</c> : 200 avec l'élément, ou 404 ProblemDetails.</summary>
internal sealed class GetItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/catalog/items/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.SendAsync(new GetItemQuery(id), cancellationToken)))
            .WithName("GetItem")
            .WithTags("Catalog")
            .ProducesProblem(StatusCodes.Status404NotFound);
}
