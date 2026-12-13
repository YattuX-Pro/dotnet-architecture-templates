using Lab.Identity.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lab.Api.Security;

/// <summary>
/// Dit à AddJwtBearer comment valider un jeton entrant, avec les mêmes <see cref="JwtOptions"/> que celles
/// qui ont servi à le signer. Un jeton est refusé (401) si une seule de ces vérifications échoue :
/// signature, émetteur, destinataire, date d'expiration, algorithme.
/// </summary>
internal sealed class ConfigureJwtBearerOptions(IOptions<JwtOptions> jwtOptions) : IConfigureNamedOptions<JwtBearerOptions>
{
    public void Configure(string? name, JwtBearerOptions options)
    {
        if (name == JwtBearerDefaults.AuthenticationScheme)
        {
            Configure(options);
        }
    }

    public void Configure(JwtBearerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var jwt = jwtOptions.Value;

        // Garde les noms courts du jeton (sub, email, role) au lieu de les traduire en longues URI
        // (http://schemas.xmlsoap.org/...). CurrentUser lit donc simplement le claim « sub ».
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.CreateSigningKey(),
            // N'accepte que l'algorithme qu'on utilise pour signer : un jeton « alg: none » ou RS256 est refusé.
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            // Tolérance entre les horloges des serveurs. 5 minutes par défaut : trop pour un jeton de 15 minutes.
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = JwtRegisteredClaimNames.Email,
            RoleClaimType = "role",
        };
    }
}
