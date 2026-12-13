using Lab.Api.Common.Messaging;
using Lab.Api.Common.Pagination;
using Lab.Api.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Features.Items.ListItems;

/// <summary>
/// Compte puis lit une page, sans suivi des modifications. L'ordre est total (date puis identifiant) :
/// sans lui, deux pages pourraient renvoyer le même élément.
/// </summary>
public sealed class ListItemsHandler(AppDbContext db) : IRequestHandler<ListItemsQuery, PagedResponse<ItemSummary>>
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
            .Select(item => new ItemSummary(item.Id, item.Title, item.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResponse<ItemSummary>(items, request.Page, request.PageSize, totalCount);
    }
}
