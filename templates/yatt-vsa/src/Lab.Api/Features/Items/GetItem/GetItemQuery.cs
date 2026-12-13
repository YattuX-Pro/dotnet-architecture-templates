using Lab.Api.Common.Messaging;

namespace Lab.Api.Features.Items.GetItem;

/// <summary>Identifiant lu dans la route de <c>GET /items/{id}</c> : la requête qui lit un élément.</summary>
public sealed record GetItemQuery(Guid Id) : IRequest<GetItemResponse>;
