using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Lab.Shared.Security;

public static class ScopeAuthorization
{
    /// <summary>
    /// Déclare une politique qui porte le nom du scope et l'exige : <c>AddScopePolicy("catalog:write")</c>.
    /// Chaque module déclare ainsi ses propres permissions, depuis sa méthode Add&lt;Module&gt;Module().
    /// </summary>
    public static AuthorizationBuilder AddScopePolicy(this AuthorizationBuilder builder, string scope)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddPolicy(scope, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(context => HasScope(context.User, scope)));
    }

    /// <summary>
    /// Un jeton peut porter ses scopes dans une seule claim séparée par des espaces (« a b ») ou dans plusieurs claims :
    /// les deux formes sont acceptées.
    /// </summary>
    public static bool HasScope(ClaimsPrincipal user, string scope)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.FindAll("scope")
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Contains(scope, StringComparer.Ordinal);
    }
}
