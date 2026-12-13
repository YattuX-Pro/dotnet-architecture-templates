using FluentValidation;
using Lab.Modules.Catalog.Persistence;
using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Lab.Shared.Pagination;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Catalog.Features.ListItems;

// Slice « lister les articles » : une liste paginée, du plus récent au plus ancien.

/// <summary>Paramètres de <c>GET /catalog/items?page=1&amp;pageSize=20</c>.</summary>
internal sealed record ListItemsQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResponse<ItemSummary>>;

/// <summary>Un article tel qu'il apparaît dans la liste.</summary>
internal sealed record ItemSummary(Guid Id, string Title, DateTimeOffset CreatedAt, int OrderedQuantity);

/// <summary>Bornes de pagination : 400 au lieu d'une requête qui lirait toute la table.</summary>
internal sealed class ListItemsValidator : AbstractValidator<ListItemsQuery>
{
    public ListItemsValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1).WithMessage("La page commence à 1.");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, Paging.MaxPageSize).WithMessage($"La taille de page doit être comprise entre 1 et {Paging.MaxPageSize}.");
    }
}

/// <summary>
/// Compte puis lit une page, sans suivi des modifications. L'ordre est total (date puis identifiant) :
/// sans lui, deux pages pourraient renvoyer le même article.
/// </summary>
internal sealed class ListItemsHandler(CatalogDbContext db) : IRequestHandler<ListItemsQuery, PagedResponse<ItemSummary>>
{
    public async Task<PagedResponse<ItemSummary>> HandleAsync(ListItemsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var totalCount = await db.Items.CountAsync(cancellationToken);
        var items = await db.Items
            .AsNoTracking()
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(item => new ItemSummary(item.Id, item.Title, item.CreatedAt, item.OrderedQuantity))
            .ToListAsync(cancellationToken);

        return new PagedResponse<ItemSummary>(items, request.Page, request.PageSize, totalCount);
    }
}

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
