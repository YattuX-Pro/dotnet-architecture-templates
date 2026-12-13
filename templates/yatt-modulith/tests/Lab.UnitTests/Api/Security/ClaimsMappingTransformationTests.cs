using System.Security.Claims;
using Lab.Api.Security;
using Lab.Shared.Security;
using Microsoft.Extensions.Options;

namespace Lab.UnitTests.Api.Security;

// Une même transformation lit les jetons de tous les fournisseurs : seule la configuration change.
public sealed class ClaimsMappingTransformationTests
{
    [Fact]
    public async Task Des_scopes_separes_par_des_espaces_deviennent_des_permissions()
    {
        var user = await TransformAsync(["scope"], new Claim("scope", "catalog:read catalog:write"));

        Permissions(user).ShouldBe(["catalog:read", "catalog:write"]);
    }

    [Fact]
    public async Task Plusieurs_claims_et_plusieurs_sources_sont_cumulees_sans_doublon()
    {
        var user = await TransformAsync(["scope", "scp", "roles"],
            new Claim("scp", "catalog:read"), new Claim("roles", "catalog:write"), new Claim("roles", "catalog:read"));

        Permissions(user).ShouldBe(["catalog:read", "catalog:write"]);
    }

    [Fact]
    public async Task Un_tableau_JSON_est_lu_element_par_element()
    {
        var user = await TransformAsync(["permissions"], new Claim("permissions", """["catalog:read","catalog:write"]"""));

        Permissions(user).ShouldBe(["catalog:read", "catalog:write"]);
    }

    [Fact]
    public async Task Un_chemin_pointe_lit_une_claim_JSON_imbriquee()
    {
        var user = await TransformAsync(["resource_access.lab-api.roles"],
            new Claim("resource_access", """{"lab-api":{"roles":["catalog:write"]},"account":{"roles":["manage-account"]}}"""));

        Permissions(user).ShouldBe(["catalog:write"]);
    }

    [Fact]
    public async Task Un_nom_de_claim_qui_contient_des_points_est_reconnu()
    {
        var user = await TransformAsync(["https://contoso.com/roles"], new Claim("https://contoso.com/roles", "catalog:write"));

        Permissions(user).ShouldBe(["catalog:write"]);
    }

    [Theory]
    [InlineData("realm_access.roles", "pas du JSON")]
    [InlineData("realm_access.roles", """{"groups":["catalog:write"]}""")]
    [InlineData("realm_access.roles.extra", """{"roles":["catalog:write"]}""")]
    public async Task Un_chemin_absent_ou_illisible_n_accorde_rien(string path, string json)
    {
        var user = await TransformAsync([path], new Claim("realm_access", json));

        Permissions(user).ShouldBeEmpty();
    }

    [Fact]
    public async Task L_identifiant_vient_de_la_claim_configuree()
    {
        var user = await TransformAsync(["scope"], userId: "oid", new Claim("sub", "par-application"), new Claim("oid", "stable"));

        user.FindFirst(AppClaimTypes.UserId)!.Value.ShouldBe("stable");
    }

    [Fact]
    public async Task Les_claims_normalisees_venues_du_jeton_sont_retirees()
    {
        var user = await TransformAsync(["scope"], new Claim(AppClaimTypes.Permission, "catalog:write"), new Claim(AppClaimTypes.UserId, "pirate"));

        Permissions(user).ShouldBeEmpty();
        user.FindFirst(AppClaimTypes.UserId).ShouldBeNull();
    }

    [Fact]
    public async Task La_transformation_ne_s_applique_qu_une_fois()
    {
        var transformation = Transformation(["scope"]);
        var once = await transformation.TransformAsync(Authenticated(new Claim("scope", "catalog:write")));

        var twice = await transformation.TransformAsync(once);

        twice.ShouldBeSameAs(once);
        Permissions(twice).ShouldBe(["catalog:write"]);
    }

    [Fact]
    public async Task Un_appelant_anonyme_n_est_pas_transforme()
    {
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity([new Claim("scope", "catalog:write")]));

        var result = await Transformation(["scope"]).TransformAsync(anonymous);

        result.ShouldBeSameAs(anonymous);
    }

    private static Task<ClaimsPrincipal> TransformAsync(string[] permissionClaims, params Claim[] claims) =>
        TransformAsync(permissionClaims, "sub", claims);

    private static Task<ClaimsPrincipal> TransformAsync(string[] permissionClaims, string userId, params Claim[] claims) =>
        Transformation(permissionClaims, userId).TransformAsync(Authenticated(claims));

    private static ClaimsMappingTransformation Transformation(string[] permissionClaims, string userId = "sub") =>
        new(Options.Create(new ClaimsMappingOptions { UserId = userId, Permissions = permissionClaims }));

    private static ClaimsPrincipal Authenticated(params Claim[] claims) => new(new ClaimsIdentity(claims, "Bearer"));

    private static string[] Permissions(ClaimsPrincipal user) =>
        user.FindAll(AppClaimTypes.Permission).Select(claim => claim.Value).Order(StringComparer.Ordinal).ToArray();
}
