using Lab.Application.Authentication.Interfaces;
using Lab.Identity.Entities;
using Lab.Identity.Localization;
using Lab.Identity.Options;
using Lab.Identity.Persistence.Contexts;
using Lab.Identity.Services;
using Lab.Identity.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Lab.Identity;

public static class DependencyInjection
{
    /// <summary>
    /// Enregistre ASP.NET Core Identity (comptes, mots de passe, verrouillage), son DbContext et la génération
    /// des JWT. Ne s'occupe pas de la validation des jetons entrants : c'est le rôle de l'Api (AddJwtBearer).
    /// </summary>
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("La chaîne de connexion 'ConnectionStrings:Database' est absente.");

        services.AddDbContext<AppIdentityDbContext>(options => options.UseNpgsql(
            connectionString,
            // Historique des migrations dans le schéma « identity » : séparé de celui d'AppDbContext.
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AppIdentityDbContext.Schema)));

        // AddIdentityCore et non AddIdentity : pas de cookies ni de pages de connexion, seulement la gestion
        // des comptes. L'API est sans état : le client prouve qui il est avec un JWT à chaque requête.
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // Le nom d'utilisateur est l'adresse e-mail, déjà validée par RegisterCommandValidator :
                // on n'y ajoute pas la liste restreinte de caractères d'Identity (qui refuserait « o'neil@… »).
                options.User.AllowedUserNameCharacters = string.Empty;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;

                // Après 5 mots de passe faux, le compte est verrouillé 15 minutes : freine les attaques par force brute.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppIdentityDbContext>()
            .AddErrorDescriber<FrenchIdentityErrorDescriber>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        return services;
    }
}
