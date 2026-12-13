using System.Security.Claims;

namespace Lab.Api.Common.Security;

/// <summary>Lit l'utilisateur de la requête HTTP en cours, à partir des claims normalisées de <see cref="AppClaimTypes"/>.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public string? Id => User?.FindFirst(AppClaimTypes.UserId)?.Value;

    public bool HasPermission(string permission) => User is { } user && PermissionPolicies.HasPermission(user, permission);
}
