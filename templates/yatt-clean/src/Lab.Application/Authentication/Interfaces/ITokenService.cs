using Lab.Application.Authentication.Models;

namespace Lab.Application.Authentication.Interfaces;

/// <summary>
/// Fabrique le jeton d'accès remis à un utilisateur authentifié. L'implémentation (JWT signé) vit dans Lab.Identity.
/// </summary>
public interface ITokenService
{
    AccessToken CreateAccessToken(AuthenticatedUser user);
}
