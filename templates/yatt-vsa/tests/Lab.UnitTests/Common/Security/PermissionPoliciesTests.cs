using System.Security.Claims;
using Lab.Api.Common.Security;

namespace Lab.UnitTests.Common.Security;

public sealed class PermissionPoliciesTests
{
    [Fact]
    public void Une_permission_normalisee_est_reconnue()
    {
        PermissionPolicies.HasPermission(User(new Claim(AppClaimTypes.Permission, "items:write")), "items:write").ShouldBeTrue();
    }

    [Theory]
    [InlineData("items:read")]
    [InlineData("items:writer")]
    [InlineData("ITEMS:WRITE")]
    public void Une_permission_voisine_ne_suffit_pas(string granted)
    {
        PermissionPolicies.HasPermission(User(new Claim(AppClaimTypes.Permission, granted)), "items:write").ShouldBeFalse();
    }

    [Fact]
    public void Une_claim_brute_du_fournisseur_ne_suffit_pas()
    {
        // Seules les claims produites par ClaimsMappingTransformation comptent.
        PermissionPolicies.HasPermission(User(new Claim("scope", "items:write")), "items:write").ShouldBeFalse();
    }

    private static ClaimsPrincipal User(params Claim[] claims) => new(new ClaimsIdentity(claims, "test"));
}
