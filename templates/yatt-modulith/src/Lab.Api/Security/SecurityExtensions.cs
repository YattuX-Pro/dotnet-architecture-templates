using Lab.Shared.Security;
using Microsoft.AspNetCore.Authentication;

namespace Lab.Api.Security;

public static class SecurityExtensions
{
    public const string CorsAllowedOriginsKey = "Cors:AllowedOrigins";

    /// <summary>
    /// Toute la sécurité de l'application, à un seul endroit : authentification par jeton JWT (Bearer), traduction des claims
    /// du fournisseur en claims de l'application, utilisateur courant, et CORS. Les modules ne voient que
    /// <see cref="ICurrentUser"/> et leurs noms de permissions, déclarés avec <see cref="PermissionPolicies.AddPermissionPolicies"/>.
    /// <para>
    /// Les paramètres du jeton (émetteur, audience, clés) viennent de la section <c>Authentication:Schemes:Bearer</c>,
    /// et l'emplacement de l'identifiant et des permissions dans le jeton de la section <c>Authentication:Claims</c>.
    /// Passer de <c>dotnet user-jwts</c> à Keycloak, Entra ID, Auth0 ou Okta ne change que la configuration.
    /// </para>
    /// </summary>
    public static IServiceCollection AddSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication().AddJwtBearer(options =>
            // Garde les noms de claims du jeton (« scope », « sub ») au lieu de les traduire en URI Microsoft.
            options.MapInboundClaims = false);
        services.AddAuthorization();

        services.AddOptions<ClaimsMappingOptions>()
            .BindConfiguration(ClaimsMappingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IClaimsTransformation, ClaimsMappingTransformation>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        // CORS : seules les origines listées (front-ends connus) peuvent appeler l'API depuis un navigateur.
        // Liste vide = aucune origine autorisée, ce qui est le bon défaut pour une API appelée de serveur à serveur.
        var allowedOrigins = configuration.GetSection(CorsAllowedOriginsKey).Get<string[]>() ?? [];
        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

        return services;
    }
}
