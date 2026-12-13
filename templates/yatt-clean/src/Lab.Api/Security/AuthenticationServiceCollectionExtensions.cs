using Lab.Application.Authentication.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Lab.Api.Security;

internal static class AuthenticationServiceCollectionExtensions
{
    /// <summary>
    /// Branche la validation des JWT entrants (schéma « Bearer »), l'autorisation et <see cref="ICurrentUser"/>.
    /// La fabrication des jetons, elle, est dans Lab.Identity : l'Api ne fait que les vérifier.
    /// </summary>
    public static IServiceCollection AddApiAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.ConfigureOptions<ConfigureJwtBearerOptions>();
        services.AddAuthorization();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        return services;
    }
}
