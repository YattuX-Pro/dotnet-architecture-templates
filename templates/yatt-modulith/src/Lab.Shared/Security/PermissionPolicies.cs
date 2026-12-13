using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Shared.Security;

public static class PermissionPolicies
{
    /// <summary>
    /// Déclare une politique par permission, qui porte son nom et l'exige : <c>services.AddPermissionPolicies("catalog:write")</c>,
    /// puis <c>RequireAuthorization("catalog:write")</c> sur l'endpoint. Chaque module déclare ainsi ses permissions
    /// depuis sa méthode Add&lt;Module&gt;Module(), sans rien savoir des jetons ni du serveur d'authentification :
    /// la politique lit la claim normalisée <see cref="AppClaimTypes.Permission"/>.
    /// </summary>
    public static IServiceCollection AddPermissionPolicies(this IServiceCollection services, params string[] permissions)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(permissions);

        var builder = services.AddAuthorizationBuilder();
        foreach (var permission in permissions)
        {
            builder.AddPolicy(permission, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => HasPermission(context.User, permission)));
        }

        return services;
    }

    /// <summary>Comparaison exacte : <c>catalog:write</c> n'accorde ni <c>CATALOG:WRITE</c> ni <c>catalog:writer</c>.</summary>
    public static bool HasPermission(ClaimsPrincipal user, string permission)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.HasClaim(claim => claim.Type == AppClaimTypes.Permission && string.Equals(claim.Value, permission, StringComparison.Ordinal));
    }
}
