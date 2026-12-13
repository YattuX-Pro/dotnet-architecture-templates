using Lab.Application.Messaging.Interfaces;
using Lab.IntegrationTests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Fixtures;

/// <summary>
/// Démarre l'API en mémoire, sans base de données (pas besoin de Docker), avec un <see cref="ThrowingSender"/> :
/// chaque appel à un endpoint lève l'exception choisie par le test.
/// L'environnement est « Production » : on vérifie ce que voit un vrai client, sans la page d'erreur du développeur.
/// </summary>
public sealed class ErrorApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        // Jamais ouverte : le ThrowingSender répond avant tout accès à la base.
        builder.UseSetting("ConnectionStrings:Database", "Host=localhost;Database=inutilisee");
        // Obligatoire au démarrage (ValidateOnStart), même si aucun jeton n'est émis ici.
        builder.UseSetting("Jwt:SigningKey", ApiFactory.SigningKey);
    }

    /// <summary>Un client HTTP dont chaque appel à un endpoint lève <paramref name="exception"/>.</summary>
    public HttpClient CreateClientThatThrows(Exception exception) =>
        WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddScoped<ISender>(_ => new ThrowingSender(exception))))
            .CreateClient();
}
