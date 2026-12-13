using Lab.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Security;

// Garde-fou : une nouvelle slice qui écrit (POST, PUT, PATCH, DELETE) sans RequireAuthorization fait échouer ce test.
// On lit les routes réellement enregistrées par l'application, pas le code source.
public sealed class EndpointSecurityConventionTests(ErrorApiFactory factory) : IClassFixture<ErrorApiFactory>
{
    private static readonly string[] ReadOnlyMethods = ["GET", "HEAD", "OPTIONS"];

    [Fact]
    public void Chaque_endpoint_qui_ecrit_exige_une_autorisation()
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();
        endpoints.ShouldNotBeEmpty();

        var unprotected = endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods
                .Any(method => !ReadOnlyMethods.Contains(method)) == true)
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
                || endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Count == 0)
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .ToList();

        unprotected.ShouldBeEmpty("Ces endpoints modifient des données sans exiger d'autorisation.");
    }
}
