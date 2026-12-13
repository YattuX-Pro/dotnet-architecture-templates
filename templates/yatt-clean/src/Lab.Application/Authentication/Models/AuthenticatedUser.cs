namespace Lab.Application.Authentication.Models;

/// <summary>
/// Ce que l'Application sait d'un utilisateur : de quoi fabriquer un jeton, sans aucun type d'ASP.NET Core Identity.
/// </summary>
public sealed record AuthenticatedUser(Guid Id, string Email, IReadOnlyList<string> Roles);
