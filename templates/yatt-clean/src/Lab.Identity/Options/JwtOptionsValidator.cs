using System.Text;
using Microsoft.Extensions.Options;

namespace Lab.Identity.Options;

/// <summary>
/// Vérifie <see cref="JwtOptions"/> au démarrage (ValidateOnStart) : une clé absente ou trop courte arrête
/// l'application tout de suite, avec un message clair, au lieu d'échouer à la première connexion.
/// </summary>
internal sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("Jwt:Issuer est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Jwt:Audience est obligatoire.");
        }

        if (Encoding.UTF8.GetByteCount(options.SigningKey) < JwtOptions.MinimumSigningKeyBytes)
        {
            failures.Add($"Jwt:SigningKey doit faire au moins {JwtOptions.MinimumSigningKeyBytes} octets. "
                + "En local : dotnet user-secrets set \"Jwt:SigningKey\" \"<clé>\" --project src/Lab.Api (voir docs/authentication.md).");
        }

        if (options.AccessTokenLifetime <= TimeSpan.Zero)
        {
            failures.Add("Jwt:AccessTokenLifetime doit être positive.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
