namespace Lab.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>Réponse de <see cref="GetCurrentUserQuery"/>.</summary>
public sealed record GetCurrentUserResponse(Guid Id, string Email, IReadOnlyList<string> Roles);
