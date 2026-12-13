using Lab.Application.Authentication.Interfaces;
using Lab.Application.Authentication.Models;
using Lab.Identity.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lab.Identity.Tokens;

/// <summary>
/// Fabrique un JWT signé en HMAC-SHA256. Le jeton contient :
/// sub (identifiant), email, role (un par rôle), jti (identifiant unique du jeton), iat/nbf/exp (dates),
/// iss et aud (émetteur et destinataire). Il est signé, pas chiffré : n'y mettez jamais de secret.
/// </summary>
internal sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken CreateAccessToken(AuthenticatedUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var jwt = options.Value;
        var now = clock.GetUtcNow();
        var expiresAt = now.Add(jwt.AccessTokenLifetime);

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
            [JwtRegisteredClaimNames.Email] = user.Email,
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
        };
        if (user.Roles.Count > 0)
        {
            claims["role"] = user.Roles.ToArray();
        }

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Claims = claims,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        });

        return new AccessToken(token, expiresAt);
    }
}
