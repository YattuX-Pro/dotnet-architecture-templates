using Lab.Api.Common.Endpoints;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Pagination;

namespace Lab.Api.Features.Items.ListItems;

/// <summary><c>GET /items</c> : 200 avec une page d'éléments, ou 400 si la pagination est hors bornes.</summary>
public sealed class ListItemsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/items", async (ISender sender, CancellationToken cancellationToken, int page = 1, int pageSize = Paging.DefaultPageSize) =>
                TypedResults.Ok(await sender.SendAsync(new ListItemsQuery(page, pageSize), cancellationToken)))
            .WithName("ListItems")
            .WithTags("Items")
            .ProducesValidationProblem();
}
