using System.Net;
using System.Net.Http.Json;
using Lab.Application.Features.Items.Commands.CreateItem;
using Lab.Application.Features.Items.Queries.GetItem;
using Lab.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Mvc;

namespace Lab.IntegrationTests.Endpoints;

public sealed class ItemEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Post_puis_Get_renvoie_l_element_cree()
    {
        var ct = TestContext.Current.CancellationToken;
        var writer = await factory.CreateAuthenticatedClientAsync(ct);

        var created = await writer.PostAsJsonAsync("/items", new CreateItemCommand("Lab 01"), ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var item = await created.Content.ReadFromJsonAsync<CreateItemResponse>(ct);
        item.ShouldNotBeNull();

        // La lecture reste ouverte à tous : le client anonyme peut relire l'élément.
        var fetched = await _client.GetFromJsonAsync<GetItemResponse>($"/items/{item.Id}", ct);
        fetched.ShouldNotBeNull();
        fetched.Title.ShouldBe("Lab 01");
    }

    [Fact]
    public async Task Post_avec_un_titre_vide_renvoie_400_ProblemDetails()
    {
        var ct = TestContext.Current.CancellationToken;
        var writer = await factory.CreateAuthenticatedClientAsync(ct);

        var response = await writer.PostAsJsonAsync("/items", new CreateItemCommand(""), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(400);
        problem.Errors["Title"].ShouldBe(["Le titre est obligatoire."]);
    }

    [Fact]
    public async Task Get_d_un_element_inconnu_renvoie_404_ProblemDetails()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();

        var response = await _client.GetAsync($"/items/{id}", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(404);
        problem.Detail.ShouldBe($"Item « {id} » est introuvable.");
        problem.Extensions.ShouldContainKey("traceId");
    }

    [Fact]
    public async Task Post_d_un_titre_deja_utilise_renvoie_409_ProblemDetails()
    {
        var ct = TestContext.Current.CancellationToken;
        var writer = await factory.CreateAuthenticatedClientAsync(ct);
        var title = $"Doublon {Guid.NewGuid()}";
        (await writer.PostAsJsonAsync("/items", new CreateItemCommand(title), ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await writer.PostAsJsonAsync("/items", new CreateItemCommand(title), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(409);
        problem.Detail.ShouldBe($"Un élément porte déjà le titre « {title} ».");
        problem.Extensions.ShouldContainKey("traceId");
    }

    [Fact]
    public async Task Post_sans_jeton_renvoie_401_ProblemDetails()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostAsJsonAsync("/items", new CreateItemCommand("Anonyme"), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Health_renvoie_200()
    {
        var response = await _client.GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
