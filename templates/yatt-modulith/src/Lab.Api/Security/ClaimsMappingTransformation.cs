using System.Security.Claims;
using System.Text.Json;
using Lab.Shared.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Lab.Api.Security;

/// <summary>
/// Le seul endroit qui connaît la forme des jetons du serveur d'authentification. Après la validation du jeton,
/// il ajoute une identité qui porte les claims normalisées de <see cref="AppClaimTypes"/> : l'identifiant de l'utilisateur
/// et une claim par permission. Les politiques d'autorisation, <see cref="ICurrentUser"/> et la limitation de débit
/// ne lisent que ces claims.
/// <para>
/// Formes reconnues pour une claim de permissions : une liste séparée par des espaces (« a b »), plusieurs claims
/// du même nom, un tableau JSON, et un chemin dans une claim JSON (<c>realm_access.roles</c>).
/// Pour un fournisseur encore plus particulier, c'est cette classe qu'on adapte, et elle seule.
/// </para>
/// </summary>
public sealed class ClaimsMappingTransformation(IOptions<ClaimsMappingOptions> options) : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        // ASP.NET Core peut appeler la transformation plusieurs fois par requête : on ne la fait qu'une fois.
        if (principal.Identity?.IsAuthenticated != true
            || principal.Identities.Any(identity => identity.AuthenticationType == AppClaimTypes.MappedIdentityType))
        {
            return Task.FromResult(principal);
        }

        var settings = options.Value;
        var mapped = new ClaimsIdentity(AppClaimTypes.MappedIdentityType);
        if (principal.FindFirst(settings.UserId)?.Value is { Length: > 0 } userId)
        {
            mapped.AddClaim(new Claim(AppClaimTypes.UserId, userId));
        }

        foreach (var permission in settings.Permissions.SelectMany(path => ReadValues(principal, path)).Distinct(StringComparer.Ordinal))
        {
            mapped.AddClaim(new Claim(AppClaimTypes.Permission, permission));
        }

        // Une claim normalisée ne peut venir que d'ici : celles qu'un jeton porterait déjà sont retirées.
        var result = new ClaimsPrincipal(principal.Identities.Select(WithoutAppClaims));
        result.AddIdentity(mapped);
        return Task.FromResult(result);
    }

    /// <summary>Valeurs d'une claim, ou d'un chemin <c>claim.propriété...</c> dans une claim JSON.</summary>
    internal static IEnumerable<string> ReadValues(ClaimsPrincipal principal, string path)
    {
        // Le nom de claim le plus long d'abord : un nom peut lui-même contenir des points (« https://contoso.com/roles »).
        for (var end = path.Length; end > 0; end = path.LastIndexOf('.', end - 1))
        {
            var claims = principal.FindAll(path[..end]).ToList();
            if (claims.Count == 0)
            {
                continue;
            }

            string[] properties = end == path.Length ? [] : path[(end + 1)..].Split('.');
            return claims.SelectMany(claim => Values(claim.Value, properties)).ToList();
        }

        return [];
    }

    private static IEnumerable<string> Values(string value, string[] properties)
    {
        if (properties.Length == 0 && !value.StartsWith('['))
        {
            return value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        try
        {
            using var document = JsonDocument.Parse(value);
            var element = document.RootElement;
            foreach (var property in properties)
            {
                if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out element))
                {
                    return [];
                }
            }

            return element.ValueKind switch
            {
                JsonValueKind.Array => element.EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.String)
                    .Select(item => item.GetString()!)
                    .ToList(),
                JsonValueKind.String => element.GetString()!.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                _ => [],
            };
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static ClaimsIdentity WithoutAppClaims(ClaimsIdentity identity) => new(
        identity.Claims.Where(claim => !claim.Type.StartsWith("app:", StringComparison.Ordinal)),
        identity.AuthenticationType,
        identity.NameClaimType,
        identity.RoleClaimType);
}
