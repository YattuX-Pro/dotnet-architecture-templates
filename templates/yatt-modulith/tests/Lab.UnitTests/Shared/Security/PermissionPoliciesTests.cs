using System.Security.Claims;
using Lab.Shared.Security;

namespace Lab.UnitTests.Shared.Security;

public sealed class PermissionPoliciesTests
{
    [Fact]
    public void Une_permission_normalisee_est_reconnue()
    {
        PermissionPolicies.HasPermission(User(new Claim(AppClaimTypes.Permission, "catalog:write")), "catalog:write").ShouldBeTrue();
    }

    [Theory]
    [InlineData("catalog:read")]
    [InlineData("catalog:writer")]
    [InlineData("CATALOG:WRITE")]
    public void Une_permission_voisine_ne_suffit_pas(string granted)
    {
        PermissionPolicies.HasPermission(User(new Claim(AppClaimTypes.Permission, granted)), "catalog:write").ShouldBeFalse();
    }

    [Fact]
    public void Une_claim_brute_du_fournisseur_ne_suffit_pas()
    {
        // Seules les claims produites par ClaimsMappingTransformation comptent.
        PermissionPolicies.HasPermission(User(new Claim("scope", "catalog:write")), "catalog:write").ShouldBeFalse();
    }

    private static ClaimsPrincipal User(params Claim[] claims) => new(new ClaimsIdentity(claims, "test"));
}
