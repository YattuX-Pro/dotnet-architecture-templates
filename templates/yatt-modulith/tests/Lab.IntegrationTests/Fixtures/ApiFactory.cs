using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Lab.IntegrationTests.Fixtures;

// Démarre l'API en mémoire contre un vrai PostgreSQL lancé par Testcontainers (Docker requis).
// Tous les modules partagent cette base, chacun dans son schéma. L'environnement est « Development » :
// les migrations de chaque module s'appliquent au démarrage, comme en local.
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async ValueTask InitializeAsync() => await _database.StartAsync();

    /// <summary>Les scopes d'un appelant autorisé à écrire dans tous les modules.</summary>
    public static readonly string[] WriterScopes = ["catalog:write", "orders:write"];

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseSetting("ConnectionStrings:Database", _database.GetConnectionString())
            // Les tests enchaînent les requêtes : la limite de débit ne doit pas les ralentir (elle a ses propres tests).
            .UseSetting("RateLimiting:PermitLimit", "100000")
            // L'outbox est lue toutes les 100 ms au lieu de chaque seconde : les tests d'événements attendent moins.
            .UseSetting("Outbox:PollingIntervalMilliseconds", "100")
            .UseTestJwt();

    /// <summary>Un client qui envoie un jeton portant les scopes d'écriture de tous les modules.</summary>
    public HttpClient CreateWriterClient() => CreateClientWithScopes(WriterScopes);

    /// <summary>Un client authentifié qui porte exactement les scopes donnés (aucun : authentifié sans droit).</summary>
    public HttpClient CreateClientWithScopes(params string[] scopes)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(scopes: scopes));
        return client;
    }

    public string ConnectionString => _database.GetConnectionString();

    /// <summary>Les tables de la base, sous la forme « schéma.table », hors schémas système.</summary>
    public async Task<IReadOnlyList<string>> QueryTablesAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_database.GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog', 'information_schema')",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var tables = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
