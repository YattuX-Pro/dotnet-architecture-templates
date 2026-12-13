using Lab.Modules.Catalog.Contracts;
using Lab.Modules.Catalog.Persistence;
using Lab.Modules.Catalog.PublicApi;
using Lab.Shared.Modules;
using Lab.Shared.Persistence;
using Lab.Shared.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Modules.Catalog;

/// <summary>
/// Point d'entrée du module Catalog : le seul type public du projet. Tout le reste est internal,
/// et les autres modules passent par <see cref="ICatalogApi"/>.
/// </summary>
public static class CatalogModule
{
    /// <summary>Schéma PostgreSQL du module : ses tables ne sont lues que par lui.</summary>
    public const string Schema = "catalog";

    public static IServiceCollection AddCatalogModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDatabase<CatalogDbContext>(configuration, Schema);
        services.AddModuleComponents(typeof(CatalogModule).Assembly);
        services.AddScoped<ICatalogApi, CatalogApi>();
        services.AddAuthorizationBuilder().AddScopePolicy(CatalogPermissions.Write);
        return services;
    }
}
