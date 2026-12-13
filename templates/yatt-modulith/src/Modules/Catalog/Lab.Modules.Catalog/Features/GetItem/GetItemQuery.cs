using Lab.Shared.Messaging;

namespace Lab.Modules.Catalog.Features.GetItem;

/// <summary>Identifiant lu dans la route de <c>GET /catalog/items/{id}</c>.</summary>
internal sealed record GetItemQuery(Guid Id) : IRequest<GetItemResponse>;
