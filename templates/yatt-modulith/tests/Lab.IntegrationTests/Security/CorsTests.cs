using Lab.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Hosting;

namespace Lab.IntegrationTests.Security;

// Une requête « preflight » (OPTIONS) est ce qu'envoie un navigateur avant un appel cross-origin.
public sealed class CorsTests(ErrorApiFactory factory) : IClassFixture<ErrorApiFactory>
{
    private const string AllowedOrigin = "https://app.example.com";

    [Fact]
    public async Task Une_origine_listee_est_autorisee()
    {
        var response = await SendPreflightAsync(AllowedOrigin);

        response.Headers.GetValues("Access-Control-Allow-Origin").ShouldBe([AllowedOrigin]);
    }

    [Fact]
    public async Task Une_origine_inconnue_n_est_pas_autorisee()
    {
        var response = await SendPreflightAsync("https://malveillant.example.net");

        response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
    }

    private async Task<HttpResponseMessage> SendPreflightAsync(string origin)
    {
        using var client = factory
            .WithWebHostBuilder(builder => builder.UseSetting("Cors:AllowedOrigins:0", AllowedOrigin))
            .CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/catalog/items");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
