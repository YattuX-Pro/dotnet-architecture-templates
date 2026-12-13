using System.Security.Claims;
using Lab.Shared.Security;

namespace Lab.UnitTests.Shared.Security;

public sealed class HasScopeTests
{
    [Fact]
    public void Un_scope_dans_une_liste_separee_par_des_espaces_est_reconnu()
    {
        ScopeAuthorization.HasScope(User(new Claim("scope", "catalog:read catalog:write")), "catalog:write").ShouldBeTrue();
    }

    [Fact]
    public void Un_scope_dans_une_claim_a_part_est_reconnu()
    {
        ScopeAuthorization.HasScope(User(new Claim("scope", "catalog:read"), new Claim("scope", "catalog:write")), "catalog:write").ShouldBeTrue();
    }

    [Theory]
    [InlineData("catalog:read")]
    [InlineData("catalog:writer")]
    [InlineData("CATALOG:WRITE")]
    public void Un_scope_voisin_ne_suffit_pas(string granted)
    {
        ScopeAuthorization.HasScope(User(new Claim("scope", granted)), "catalog:write").ShouldBeFalse();
    }

    [Fact]
    public void Sans_claim_scope_aucun_droit()
    {
        ScopeAuthorization.HasScope(User(), "catalog:write").ShouldBeFalse();
    }

    private static ClaimsPrincipal User(params Claim[] claims) => new(new ClaimsIdentity(claims, "test"));
}
