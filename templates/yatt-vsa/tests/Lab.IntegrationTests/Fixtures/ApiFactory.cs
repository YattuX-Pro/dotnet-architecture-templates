using System.Net.Http.Headers;
using Lab.Api.Common.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace Lab.IntegrationTests.Fixtures;

// Démarre l'API en mémoire contre un vrai PostgreSQL lancé par Testcontainers (Docker requis).
// L'environnement est « Development » : les migrations s'appliquent au démarrage, comme en local.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async ValueTask InitializeAsync() => await _database.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseSetting("ConnectionStrings:Database", _database.GetConnectionString())
            // Les tests enchaînent les requêtes : la limite de débit ne doit pas les ralentir (elle a ses propres tests).
            .UseSetting("RateLimiting:PermitLimit", "100000")
            .UseTestJwt();

    /// <summary>Un client qui envoie un jeton portant le scope d'écriture, comme un appelant autorisé.</summary>
    public HttpClient CreateWriterClient() => CreateClientWithScopes(AuthorizationPolicies.ItemsWrite);

    /// <summary>Un client authentifié qui porte exactement les scopes donnés (aucun : authentifié sans droit).</summary>
    public HttpClient CreateClientWithScopes(params string[] scopes)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(scopes: scopes));
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
