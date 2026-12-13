namespace Lab.Api.Security;

public static class SecurityExtensions
{
    public const string CorsAllowedOriginsKey = "Cors:AllowedOrigins";

    /// <summary>
    /// Authentification par jeton JWT (Bearer) et CORS, communs à tous les modules.
    /// Les politiques d'autorisation, elles, sont déclarées par chaque module (scopes <c>catalog:write</c>, <c>orders:write</c>...).
    /// <para>
    /// Les paramètres du jeton (émetteur, audience, clés) viennent de la section <c>Authentication:Schemes:Bearer</c>,
    /// remplie en local par <c>dotnet user-jwts</c> et en production par votre fournisseur d'identité (Entra ID, Auth0, Keycloak...).
    /// </para>
    /// </summary>
    public static IServiceCollection AddSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication().AddJwtBearer(options =>
            // Garde les noms de claims du jeton (« scope », « sub ») au lieu de les traduire en URI Microsoft.
            options.MapInboundClaims = false);
        services.AddAuthorization();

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
