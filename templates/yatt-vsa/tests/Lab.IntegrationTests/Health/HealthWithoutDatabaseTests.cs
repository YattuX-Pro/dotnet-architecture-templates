using System.Net;
using Lab.IntegrationTests.Fixtures;

namespace Lab.IntegrationTests.Health;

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
