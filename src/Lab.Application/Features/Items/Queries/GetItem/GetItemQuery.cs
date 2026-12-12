using Lab.Application.Messaging.Interfaces;

namespace Lab.Application.Features.Items.Queries.GetItem;

/// <summary>
/// Requête : lire un élément par son identifiant (GET /items/{id}). Elle ne modifie rien
/// et lève <see cref="Lab.Domain.Exceptions.NotFoundException"/> (404) si l'élément n'existe pas. Traitée par <see cref="GetItemQueryHandler"/>.
/// </summary>
public sealed record GetItemQuery(Guid Id) : IRequest<GetItemResponse>;
