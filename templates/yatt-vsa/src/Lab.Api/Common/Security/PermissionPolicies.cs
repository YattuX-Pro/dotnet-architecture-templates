using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Lab.Api.Common.Security;

public static class PermissionPolicies
{
    /// <summary>
    /// Une politique par permission, qui porte son nom et l'exige : <c>RequireAuthorization("items:write")</c>.
    /// Elle lit la claim normalisée <see cref="AppClaimTypes.Permission"/>, donc elle marche avec tout serveur d'authentification.
    /// </summary>
    public static AuthorizationBuilder AddPermissionPolicies(this AuthorizationBuilder builder, params string[] permissions)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(permissions);

        foreach (var permission in permissions)
        {
            builder.AddPolicy(permission, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => HasPermission(context.User, permission)));
        }

        return builder;
    }

    /// <summary>Comparaison exacte : <c>items:write</c> n'accorde ni <c>ITEMS:WRITE</c> ni <c>items:writer</c>.</summary>
    public static bool HasPermission(ClaimsPrincipal user, string permission)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.HasClaim(claim => claim.Type == AppClaimTypes.Permission && string.Equals(claim.Value, permission, StringComparison.Ordinal));
    }
}
