using System.Security.Claims;
using Lab.Api.Common.Security;

namespace Lab.UnitTests.Common.Security;

public sealed class HasScopeTests
{
    [Fact]
    public void Un_scope_dans_une_liste_separee_par_des_espaces_est_reconnu()
    {
        SecurityExtensions.HasScope(User(new Claim("scope", "items:read items:write")), "items:write").ShouldBeTrue();
    }

    [Fact]
    public void Un_scope_dans_une_claim_a_part_est_reconnu()
    {
        SecurityExtensions.HasScope(User(new Claim("scope", "items:read"), new Claim("scope", "items:write")), "items:write").ShouldBeTrue();
    }

    [Theory]
    [InlineData("items:read")]
    [InlineData("items:writer")]
    [InlineData("ITEMS:WRITE")]
    public void Un_scope_voisin_ne_suffit_pas(string granted)
    {
        SecurityExtensions.HasScope(User(new Claim("scope", granted)), "items:write").ShouldBeFalse();
    }

    [Fact]
    public void Sans_claim_scope_aucun_droit()
    {
        SecurityExtensions.HasScope(User(), "items:write").ShouldBeFalse();
    }

    private static ClaimsPrincipal User(params Claim[] claims) => new(new ClaimsIdentity(claims, "test"));
}
