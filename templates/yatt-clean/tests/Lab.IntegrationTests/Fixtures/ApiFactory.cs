using System.Net.Http.Headers;
using System.Net.Http.Json;
using Lab.Application.Features.Auth.Commands.Login;
using Lab.Application.Features.Auth.Commands.Register;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace Lab.IntegrationTests.Fixtures;

// Démarre l'API en mémoire contre un vrai PostgreSQL lancé par Testcontainers (Docker requis).
// L'environnement est « Development » : les migrations des deux DbContext s'appliquent au démarrage, comme en local.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Clé de signature propre aux tests (au moins 32 octets). En vrai, elle vient d'un secret.</summary>
    public const string SigningKey = "cle-de-signature-des-tests-integration-0123456789";

    /// <summary>Un mot de passe qui respecte les règles d'Identity (8 caractères, chiffre, majuscule, minuscule).</summary>
    public const string ValidPassword = "Motdepasse1";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async ValueTask InitializeAsync() => await _database.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseSetting("ConnectionStrings:Database", _database.GetConnectionString())
            .UseSetting("Jwt:SigningKey", SigningKey);

    /// <summary>
    /// Un client connecté comme un vrai utilisateur : crée un compte neuf par POST /auth/register,
    /// obtient un jeton par POST /auth/login, puis l'envoie dans chaque requête. Rien n'est contourné.
    /// </summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(CancellationToken cancellationToken)
    {
        var client = CreateClient();
        var email = $"user-{Guid.NewGuid():N}@lab.dev";

        (await client.PostAsJsonAsync("/auth/register", new RegisterCommand(email, ValidPassword), cancellationToken))
            .EnsureSuccessStatusCode();
        var login = await client.PostAsJsonAsync("/auth/login", new LoginCommand(email, ValidPassword), cancellationToken);
        login.EnsureSuccessStatusCode();
        var token = await login.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken)
            ?? throw new InvalidOperationException("POST /auth/login n'a pas renvoyé de jeton.");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
