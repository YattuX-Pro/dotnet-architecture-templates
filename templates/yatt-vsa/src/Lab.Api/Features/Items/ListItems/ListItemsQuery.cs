using Lab.Api.Common.Messaging;
using Lab.Api.Common.Pagination;

namespace Lab.Api.Features.Items.ListItems;

/// <summary>Paramètres de <c>GET /items?page=1&amp;pageSize=20</c> : la requête qui lit une page d'éléments.</summary>
public sealed record ListItemsQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResponse<ItemSummary>>;
