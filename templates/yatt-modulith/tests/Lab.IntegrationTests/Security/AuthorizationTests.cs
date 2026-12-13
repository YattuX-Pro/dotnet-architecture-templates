using System.Net;
using System.Net.Http.Json;
using Lab.IntegrationTests.Fixtures;
using Lab.Modules.Catalog.Features.CreateItem;
using Lab.Modules.Orders.Features.PlaceOrder;
using Microsoft.AspNetCore.Mvc;

namespace Lab.IntegrationTests.Security;

// Les trois cas d'un endpoint protégé : pas de jeton, un jeton sans le bon droit, un jeton avec.
// Chaque module a ses propres scopes : un droit sur Catalog ne donne aucun droit sur Orders.
public sealed class AuthorizationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Ecrire_sans_jeton_renvoie_401_ProblemDetails()
    {
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var response = await client.PostAsJsonAsync("/catalog/items", new CreateItemCommand("Sans jeton"), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(ct))!.Status.ShouldBe(401);
    }

    [Fact]
    public async Task Le_scope_d_un_module_ne_donne_aucun_droit_sur_un_autre()
    {
        using var client = factory.CreateClientWithScopes("catalog:write");
        var ct = TestContext.Current.CancellationToken;

        var response = await client.PostAsJsonAsync("/orders", new PlaceOrderCommand(Guid.NewGuid(), 1), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Ecrire_avec_un_jeton_falsifie_renvoie_401()
    {
        using var client = factory.CreateClient();
        // Jeton bien formé mais dont la signature ne correspond plus au contenu.
        client.DefaultRequestHeaders.Authorization = new("Bearer", TestJwt.CreateToken(scopes: "catalog:write")[..^4] + "AAAA");

        var response = await client.PostAsJsonAsync("/catalog/items", new CreateItemCommand("Faux jeton"), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Ecrire_avec_le_scope_du_module_renvoie_201()
    {
        using var client = factory.CreateClientWithScopes("catalog:write");

        var response = await client.PostAsJsonAsync("/catalog/items", new CreateItemCommand($"Autorisé {Guid.NewGuid()}"), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }
}
