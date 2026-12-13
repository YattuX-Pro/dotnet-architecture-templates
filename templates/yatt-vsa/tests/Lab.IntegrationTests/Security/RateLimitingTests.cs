using System.Net;
using System.Net.Http.Json;
using Lab.Api.Common.Exceptions;
using Lab.Api.Common.Messaging;
using Lab.IntegrationTests.Fakes;
using Lab.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Security;

public sealed class RateLimitingTests(ErrorApiFactory factory) : IClassFixture<ErrorApiFactory>
{
    private const string AnyItemUrl = "/items/0190a000-0000-7000-8000-000000000001";

    [Fact]
    public async Task Au_dela_de_la_limite_la_requete_recoit_429_ProblemDetails_avec_Retry_After()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = ClientWithLimit(permitLimit: 2);

        (await client.GetAsync(AnyItemUrl, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync(AnyItemUrl, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var rejected = await client.GetAsync(AnyItemUrl, ct);

        rejected.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        rejected.Headers.RetryAfter.ShouldNotBeNull();
        rejected.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = await rejected.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(429);
        problem.Extensions.ShouldContainKey("traceId");
    }

    [Fact]
    public async Task Les_sondes_de_sante_ne_sont_jamais_limitees()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = ClientWithLimit(permitLimit: 1);

        foreach (var _ in Enumerable.Range(0, 5))
        {
            (await client.GetAsync("/health/live", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    private HttpClient ClientWithLimit(int permitLimit) =>
        factory.WithWebHostBuilder(builder => builder
                .UseSetting("RateLimiting:PermitLimit", permitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .ConfigureTestServices(services =>
                    services.AddScoped<ISender>(_ => new ThrowingSender(new NotFoundException("Item", 1)))))
            .CreateClient();
}
