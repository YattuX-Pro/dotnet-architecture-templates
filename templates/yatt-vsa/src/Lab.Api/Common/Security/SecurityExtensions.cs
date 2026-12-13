using System.Security.Claims;

namespace Lab.Api.Common.Security;

public static class SecurityExtensions
{
    public const string CorsAllowedOriginsKey = "Cors:AllowedOrigins";

    /// <summary>
    /// Authentification par jeton JWT (Bearer), autorisation par scope, et CORS.
    /// <para>
    /// Les paramètres du jeton (émetteur, audience, clés) viennent de la section <c>Authentication:Schemes:Bearer</c>,
    /// remplie en local par <c>dotnet user-jwts</c> et en production par votre fournisseur d'identité (Entra ID, Auth0, Keycloak...).
    /// Le code ne change pas d'un environnement à l'autre : seule la configuration change.
    /// </para>
    /// </summary>
    public static IServiceCollection AddSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication().AddJwtBearer(options =>
            // Garde les noms de claims du jeton (« scope », « sub ») au lieu de les traduire en URI Microsoft.
            options.MapInboundClaims = false);

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.ItemsWrite, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => HasScope(context.User, AuthorizationPolicies.ItemsWrite)));

        // CORS : seules les origines listées (front-ends connus) peuvent appeler l'API depuis un navigateur.
        // Liste vide = aucune origine autorisée, ce qui est le bon défaut pour une API appelée de serveur à serveur.
        var allowedOrigins = configuration.GetSection(CorsAllowedOriginsKey).Get<string[]>() ?? [];
        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

        return services;
    }

    /// <summary>
    /// Un jeton peut porter ses scopes dans une seule claim séparée par des espaces (« a b ») ou dans plusieurs claims :
    /// les deux formes sont acceptées.
    /// </summary>
    public static bool HasScope(ClaimsPrincipal user, string scope)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.FindAll("scope")
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Contains(scope, StringComparer.Ordinal);
    }
}
