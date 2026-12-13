using Lab.Application.Messaging.Interfaces;

namespace Lab.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>
/// Requête : qui suis-je ? (GET /auth/me). Aucun paramètre : l'utilisateur vient du jeton, via ICurrentUser.
/// </summary>
public sealed record GetCurrentUserQuery : IRequest<GetCurrentUserResponse>;
