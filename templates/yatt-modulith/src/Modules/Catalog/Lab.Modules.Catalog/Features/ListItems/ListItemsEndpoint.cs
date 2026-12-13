using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Lab.Shared.Pagination;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Lab.Modules.Catalog.Features.ListItems;

/// <summary><c>GET /catalog/items</c> : 200 avec une page d'articles, ou 400 si la pagination est hors bornes.</summary>
internal sealed class ListItemsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/catalog/items", async (ISender sender, CancellationToken cancellationToken, int page = 1, int pageSize = Paging.DefaultPageSize) =>
                TypedResults.Ok(await sender.SendAsync(new ListItemsQuery(page, pageSize), cancellationToken)))
            .WithName("ListItems")
            .WithTags("Catalog")
            .ProducesValidationProblem();
}
