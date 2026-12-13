using Lab.Shared.Messaging;
using Lab.Shared.Pagination;

namespace Lab.Modules.Catalog.Features.ListItems;

/// <summary>Paramètres de <c>GET /catalog/items?page=1&amp;pageSize=20</c>.</summary>
internal sealed record ListItemsQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResponse<ItemSummary>>;
