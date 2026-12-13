using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Lab.Identity.Options;

/// <summary>
/// Réglages des jetons, lus dans la section « Jwt » de la configuration. Les mêmes valeurs servent à les
/// signer (Lab.Identity) et à les valider (Lab.Api) : une seule source de vérité.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Taille minimale de la clé HMAC-SHA256 : 256 bits, soit 32 octets.</summary>
    public const int MinimumSigningKeyBytes = 32;

    /// <summary>Qui émet le jeton (claim « iss »). L'API refuse un jeton émis par quelqu'un d'autre.</summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>À qui le jeton est destiné (claim « aud »). L'API refuse un jeton prévu pour une autre API.</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Clé secrète de signature, au moins 32 octets. Jamais dans appsettings.json : user-secrets en local,
    /// variable d'environnement ou coffre de secrets ailleurs. Qui la connaît peut fabriquer n'importe quel jeton.
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Durée de vie d'un jeton d'accès. Courte : un jeton volé ne sert pas longtemps.</summary>
    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromMinutes(15);

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
