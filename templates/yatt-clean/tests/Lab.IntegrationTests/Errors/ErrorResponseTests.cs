using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Lab.Domain.Exceptions;
using Lab.IntegrationTests.Fixtures;

namespace Lab.IntegrationTests.Errors;

// Un test par type d'erreur : le bon code HTTP, et toujours le même format ProblemDetails avec un traceId.
// Le faux expéditeur lève l'exception voulue : on teste la traduction exception → HTTP, pas le métier.
public sealed class ErrorResponseTests(ErrorApiFactory factory) : IClassFixture<ErrorApiFactory>
{
    private const string AnyItemUrl = "/items/0190a000-0000-7000-8000-000000000001";

    [Fact]
    public async Task ValidationException_renvoie_400_avec_les_erreurs_par_champ()
    {
        var exception = new ValidationException([new ValidationFailure("Title", "Le titre est obligatoire.")]);

        var problem = await GetProblemAsync(exception, HttpStatusCode.BadRequest);

        problem.GetProperty("title").GetString().ShouldBe("Requête invalide");
        problem.GetProperty("errors").GetProperty("Title")[0].GetString().ShouldBe("Le titre est obligatoire.");
    }

    [Fact]
    public async Task DomainException_renvoie_400_avec_la_regle_non_respectee()
    {
        var problem = await GetProblemAsync(new DomainException("Le titre est obligatoire."), HttpStatusCode.BadRequest);

        problem.GetProperty("title").GetString().ShouldBe("Règle métier non respectée");
        problem.GetProperty("detail").GetString().ShouldBe("Le titre est obligatoire.");
    }

    [Fact]
    public async Task NotFoundException_renvoie_404()
    {
        var problem = await GetProblemAsync(new NotFoundException("Item", 42), HttpStatusCode.NotFound);

        problem.GetProperty("title").GetString().ShouldBe("Ressource introuvable");
        problem.GetProperty("detail").GetString().ShouldBe("Item « 42 » est introuvable.");
    }

    [Fact]
    public async Task ConflictException_renvoie_409()
    {
        var problem = await GetProblemAsync(new ConflictException("Un élément porte déjà le titre « Lab 01 »."), HttpStatusCode.Conflict);

        problem.GetProperty("title").GetString().ShouldBe("Conflit");
        problem.GetProperty("detail").GetString().ShouldBe("Un élément porte déjà le titre « Lab 01 ».");
    }

    [Fact]
    public async Task UnauthorizedException_renvoie_401()
    {
        var problem = await GetProblemAsync(new UnauthorizedException("Adresse e-mail ou mot de passe incorrect."), HttpStatusCode.Unauthorized);

        problem.GetProperty("title").GetString().ShouldBe("Non authentifié");
        problem.GetProperty("detail").GetString().ShouldBe("Adresse e-mail ou mot de passe incorrect.");
    }

    [Fact]
    public async Task Une_exception_inattendue_renvoie_500_sans_aucun_detail_technique()
    {
        var exception = new InvalidOperationException("Connexion refusée : Password=secret123");
        var client = factory.CreateClientThatThrows(exception);

        var response = await client.GetAsync(AnyItemUrl, TestContext.Current.CancellationToken);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldNotContain("secret123");
        body.ShouldNotContain(nameof(InvalidOperationException));
        body.ShouldNotContain("   at ");   // une ligne de pile d'appel

        var problem = await ShouldBeProblemAsync(response, HttpStatusCode.InternalServerError);
        problem.GetProperty("title").GetString().ShouldBe("Erreur interne");
        problem.GetProperty("detail").GetString().ShouldNotBeNull().ShouldContain("traceId");
    }

    [Fact]
    public async Task Une_route_inconnue_renvoie_aussi_un_ProblemDetails()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/route-qui-n-existe-pas", TestContext.Current.CancellationToken);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound);
    }

    private async Task<JsonElement> GetProblemAsync(Exception exception, HttpStatusCode expectedStatus)
    {
        var client = factory.CreateClientThatThrows(exception);
        var response = await client.GetAsync(AnyItemUrl, TestContext.Current.CancellationToken);
        return await ShouldBeProblemAsync(response, expectedStatus);
    }

    // Le format commun à toutes les erreurs : application/problem+json, status, title, type, instance et traceId.
    private static async Task<JsonElement> ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        response.StatusCode.ShouldBe(expectedStatus);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        problem.GetProperty("status").GetInt32().ShouldBe((int)expectedStatus);
        problem.GetProperty("title").GetString().ShouldNotBeNullOrWhiteSpace();
        problem.GetProperty("type").GetString().ShouldStartWith("https://");
        problem.GetProperty("instance").GetString().ShouldStartWith("GET /");
        problem.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
        return problem;
    }
}
