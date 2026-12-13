using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Lab.Application.Features.Auth.Commands.Login;
using Lab.Application.Features.Auth.Commands.Register;
using Lab.Application.Features.Auth.Queries.GetCurrentUser;
using Lab.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lab.IntegrationTests.Auth;

// Le parcours complet, contre l'API et un vrai PostgreSQL : inscription, connexion, appel avec le jeton.
public sealed class AuthEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@lab.dev";

    [Fact]
    public async Task Register_cree_le_compte_et_renvoie_201()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = NewEmail();

        var response = await _client.PostAsJsonAsync("/auth/register", new RegisterCommand(email, ApiFactory.ValidPassword), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var user = await response.Content.ReadFromJsonAsync<RegisterResponse>(ct);
        user.ShouldNotBeNull();
        user.Email.ShouldBe(email);
        user.Id.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public async Task Register_d_une_adresse_deja_utilisee_renvoie_409()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = NewEmail();
        await RegisterAsync(email, ct);

        var response = await _client.PostAsJsonAsync("/auth/register", new RegisterCommand(email.ToUpperInvariant(), ApiFactory.ValidPassword), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict); // la casse ne compte pas : Identity normalise l'adresse
    }

    [Fact]
    public async Task Register_avec_un_mot_de_passe_trop_faible_renvoie_400_avec_les_regles_non_respectees()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostAsJsonAsync("/auth/register", new RegisterCommand(NewEmail(), "abc"), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Errors["Password"].ShouldBe(
        [
            "Le mot de passe doit contenir au moins 8 caractères.",
            "Le mot de passe doit contenir au moins un chiffre.",
            "Le mot de passe doit contenir au moins une majuscule.",
        ]);
    }

    [Fact]
    public async Task Login_renvoie_un_jeton_signe_avec_les_bons_claims()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = NewEmail();
        var user = await RegisterAsync(email, ct);
        var before = DateTimeOffset.UtcNow;

        var response = await _client.PostAsJsonAsync("/auth/login", new LoginCommand(email, ApiFactory.ValidPassword), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(ct);
        login.ShouldNotBeNull();
        login.TokenType.ShouldBe("Bearer");
        login.ExpiresAt.ShouldBeInRange(before.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(16));

        // Un JWT se lit sans clé (il est signé, pas chiffré) : on vérifie ce qu'il annonce.
        var token = new JsonWebTokenHandler().ReadJsonWebToken(login.AccessToken);
        token.Subject.ShouldBe(user.Id.ToString());
        token.GetClaim("email").Value.ShouldBe(email);
        token.Issuer.ShouldBe("lab-api");
        token.Audiences.ShouldBe(["lab-api"]);
        token.Alg.ShouldBe(SecurityAlgorithms.HmacSha256);
    }

    [Fact]
    public async Task Login_avec_un_mauvais_mot_de_passe_renvoie_401_sans_dire_ce_qui_est_faux()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = NewEmail();
        await RegisterAsync(email, ct);

        var wrongPassword = await _client.PostAsJsonAsync("/auth/login", new LoginCommand(email, "Mauvais1motdepasse"), ct);
        var unknownEmail = await _client.PostAsJsonAsync("/auth/login", new LoginCommand(NewEmail(), ApiFactory.ValidPassword), ct);

        foreach (var response in new[] { wrongPassword, unknownEmail })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
            problem.ShouldNotBeNull();
            problem.Detail.ShouldBe(LoginCommandHandler.InvalidCredentialsMessage);
        }
    }

    [Fact]
    public async Task Le_compte_est_verrouille_apres_5_mots_de_passe_faux()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = NewEmail();
        await RegisterAsync(email, ct);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await _client.PostAsJsonAsync("/auth/login", new LoginCommand(email, "Mauvais1motdepasse"), ct);
        }

        // Même le bon mot de passe est refusé pendant le verrouillage, avec la même réponse.
        var response = await _client.PostAsJsonAsync("/auth/login", new LoginCommand(email, ApiFactory.ValidPassword), ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_avec_un_jeton_renvoie_l_utilisateur_connecte()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = await factory.CreateAuthenticatedClientAsync(ct);

        var me = await client.GetFromJsonAsync<GetCurrentUserResponse>("/auth/me", ct);

        me.ShouldNotBeNull();
        me.Email.ShouldEndWith("@lab.dev");
        me.Roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task Me_sans_jeton_renvoie_401_ProblemDetails()
    {
        var response = await _client.GetAsync("/auth/me", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    public static TheoryData<string, string> ForgedTokens => new()
    {
        // description,                     jeton
        { "signé avec une autre clé",       Forge(key: "une-autre-cle-que-personne-ne-connait-0123456789") },
        { "expiré",                         Forge(expires: DateTime.UtcNow.AddMinutes(-5)) },
        { "émis par un autre émetteur",     Forge(issuer: "pirate") },
        { "destiné à une autre API",        Forge(audience: "autre-api") },
    };

    [Theory]
    [MemberData(nameof(ForgedTokens))]
    public async Task Un_jeton_invalide_est_refuse_avec_401(string description, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, description);
    }

    private async Task<RegisterResponse> RegisterAsync(string email, CancellationToken cancellationToken)
    {
        var response = await _client.PostAsJsonAsync("/auth/register", new RegisterCommand(email, ApiFactory.ValidPassword), cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RegisterResponse>(cancellationToken))!;
    }

    // Fabrique un jeton qui ressemble à un vrai, avec un seul défaut : celui qu'on veut voir refusé.
    private static string Forge(
        string key = ApiFactory.SigningKey,
        DateTime? expires = null,
        string issuer = "lab-api",
        string audience = "lab-api")
    {
        var expiresAt = expires ?? DateTime.UtcNow.AddMinutes(10);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity([new Claim("sub", Guid.NewGuid().ToString())]),
            NotBefore = expiresAt.AddMinutes(-20),
            IssuedAt = expiresAt.AddMinutes(-20),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        });
    }
}
