using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Lab.Api.Features.Items.CreateItem;
using Lab.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Hosting;

namespace Lab.IntegrationTests.Security;

// Changer de serveur d'authentification ne change que la configuration (Authentication:Claims) :
// ces tests imitent les jetons de plusieurs fournisseurs, avec le même code.
public sealed class ClaimsMappingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Des_roles_Keycloak_dans_realm_access_accordent_la_permission()
    {
        var token = new Dictionary<string, object>
        {
            ["sub"] = "keycloak-user",
            ["realm_access"] = new Dictionary<string, object> { ["roles"] = new[] { "offline_access", "items:write" } },
        };

        var response = await PostItemAsync("realm_access.roles", token);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Des_permissions_Auth0_en_tableau_accordent_la_permission()
    {
        var token = new Dictionary<string, object>
        {
            ["sub"] = "auth0|user",
            ["permissions"] = new[] { "items:read", "items:write" },
        };

        var response = await PostItemAsync("permissions", token);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Une_claim_hors_configuration_n_accorde_rien()
    {
        var token = new Dictionary<string, object> { ["sub"] = "user", ["roles"] = new[] { "items:write" } };

        var response = await PostItemAsync("scope", token);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Une_claim_normalisee_venue_du_jeton_est_ignoree()
    {
        var token = new Dictionary<string, object> { ["sub"] = "user", ["app:permission"] = "items:write" };

        var response = await PostItemAsync("scope", token);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<HttpResponseMessage> PostItemAsync(string permissionClaim, Dictionary<string, object> claims)
    {
        using var api = factory.WithWebHostBuilder(builder => builder
            .UseSetting("Authentication:Claims:Permissions:0", permissionClaim)
            .UseSetting("Authentication:Claims:Permissions:1", permissionClaim));
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(claims));

        return await client.PostAsJsonAsync("/items", new CreateItemCommand($"Élément {Guid.NewGuid()}"), TestContext.Current.CancellationToken);
    }
}
