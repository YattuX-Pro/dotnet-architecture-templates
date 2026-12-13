using Lab.Api.Common.Endpoints;
using Lab.Api.Common.Messaging;

namespace Lab.Api.Features.Items.GetItem;

/// <summary><c>GET /items/{id}</c> : 200 avec l'élément, ou 404 ProblemDetails.</summary>
public sealed class GetItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/items/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.SendAsync(new GetItemQuery(id), cancellationToken)))
            .WithName("GetItem")
            .WithTags("Items")
            .ProducesProblem(StatusCodes.Status404NotFound);
}
