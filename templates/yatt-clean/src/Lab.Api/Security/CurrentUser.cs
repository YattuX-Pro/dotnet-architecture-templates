using Lab.Application.Authentication.Interfaces;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Lab.Api.Security;

/// <summary>
/// Implémente <see cref="ICurrentUser"/> à partir de l'utilisateur de la requête HTTP en cours,
/// que le middleware d'authentification a rempli depuis le jeton. C'est le seul endroit qui lit le HttpContext.
/// </summary>
internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id)
            ? id
            : null;

    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;
}
