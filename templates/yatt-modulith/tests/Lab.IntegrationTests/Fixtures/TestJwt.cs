using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lab.IntegrationTests.Fixtures;

/// <summary>
/// Émet de vrais jetons JWT signés pour les tests, et configure l'API pour les accepter.
/// C'est le même mécanisme qu'en production (validation de signature, d'émetteur et d'audience) :
/// seule la clé change. Rien n'est contourné.
/// </summary>
public static class TestJwt
{
    public const string Issuer = "lab-tests";
    public const string Audience = "lab-api";

    // Clé symétrique propre aux tests, 256 bits.
    private static readonly byte[] SigningKey = "cle-de-signature-des-tests-integration-32o"u8.ToArray();

    /// <summary>Déclare l'émetteur, l'audience et la clé dans la configuration lue par AddJwtBearer().</summary>
    public static IWebHostBuilder UseTestJwt(this IWebHostBuilder builder)
    {
        const string bearer = "Authentication:Schemes:Bearer";
        return builder
            .UseSetting($"{bearer}:ValidIssuer", Issuer)
            .UseSetting($"{bearer}:ValidAudiences:0", Audience)
            .UseSetting($"{bearer}:SigningKeys:0:Issuer", Issuer)
            .UseSetting($"{bearer}:SigningKeys:0:Value", Convert.ToBase64String(SigningKey));
    }

    /// <summary>Un jeton valide une heure, pour l'utilisateur <paramref name="subject"/>, avec les scopes donnés.</summary>
    public static string CreateToken(string subject = "test-user", params string[] scopes)
    {
        var claims = new List<Claim> { new("sub", subject) };
        if (scopes.Length > 0)
        {
            claims.Add(new Claim("scope", string.Join(' ', scopes)));
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(SigningKey), SecurityAlgorithms.HmacSha256),
        });
    }

    /// <summary>
    /// Un jeton valide une heure qui porte exactement les claims données, sous leur forme JSON (texte, tableau, objet) :
    /// de quoi imiter le jeton de n'importe quel serveur d'authentification.
    /// </summary>
    public static string CreateToken(IDictionary<string, object> claims) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Claims = claims,
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(SigningKey), SecurityAlgorithms.HmacSha256),
        });
}
