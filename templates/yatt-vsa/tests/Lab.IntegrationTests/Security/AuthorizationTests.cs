using System.Net;
using System.Net.Http.Json;
using Lab.Api.Features.Items.CreateItem;
using Lab.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Mvc;

namespace Lab.IntegrationTests.Security;

// Les trois cas d'un endpoint protégé : pas de jeton, un jeton sans le bon droit, un jeton avec.
public sealed class AuthorizationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Ecrire_sans_jeton_renvoie_401_ProblemDetails()
    {
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var response = await client.PostAsJsonAsync("/items", new CreateItemCommand("Sans jeton"), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(ct))!.Status.ShouldBe(401);
    }

    [Fact]
    public async Task Ecrire_avec_un_jeton_sans_le_scope_renvoie_403_ProblemDetails()
    {
        using var client = factory.CreateClientWithScopes("items:read");
        var ct = TestContext.Current.CancellationToken;

        var response = await client.PostAsJsonAsync("/items", new CreateItemCommand("Sans le scope"), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Ecrire_avec_un_jeton_d_un_autre_emetteur_renvoie_401()
    {
        using var client = factory.CreateClient();
        // Jeton bien formé mais signé par personne de connu : la signature ne se vérifie pas.
        client.DefaultRequestHeaders.Authorization = new("Bearer", TestJwt.CreateToken(scopes: "items:write")[..^4] + "AAAA");

        var response = await client.PostAsJsonAsync("/items", new CreateItemCommand("Faux jeton"), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Ecrire_avec_le_scope_items_write_renvoie_201()
    {
        using var client = factory.CreateWriterClient();

        var response = await client.PostAsJsonAsync("/items", new CreateItemCommand($"Autorisé {Guid.NewGuid()}"), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }
}
