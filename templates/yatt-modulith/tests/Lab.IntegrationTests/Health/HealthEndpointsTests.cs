using System.Net;
using Lab.IntegrationTests.Fixtures;

namespace Lab.IntegrationTests.Health;

public sealed class HealthEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Live_renvoie_200_sans_jeton()
    {
        var response = await _client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ready_renvoie_200_quand_la_base_repond()
    {
        var response = await _client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}

// Sans base joignable : l'API est vivante (ne pas la redémarrer) mais pas prête (ne pas lui envoyer de trafic).
public sealed class HealthWithoutDatabaseTests(ErrorApiFactory factory) : IClassFixture<ErrorApiFactory>
{
    [Fact]
    public async Task Live_reste_200_et_Ready_passe_a_503()
    {
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        (await client.GetAsync("/health/live", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/health/ready", ct)).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }
}
