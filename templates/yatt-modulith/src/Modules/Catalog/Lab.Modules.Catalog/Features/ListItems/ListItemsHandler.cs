using Lab.Modules.Catalog.Persistence;
using Lab.Shared.Messaging;
using Lab.Shared.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Catalog.Features.ListItems;

// Slice « lister les articles » : une liste paginée, du plus récent au plus ancien.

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
