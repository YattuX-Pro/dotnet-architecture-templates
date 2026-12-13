using Lab.Modules.Orders.Persistence;
using Lab.Shared.Modules;
using Lab.Shared.Persistence;
using Lab.Shared.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Modules.Orders;

/// <summary>
/// Point d'entrée du module Orders : le seul type public du projet.
/// Il utilise le module Catalog uniquement par son contrat (ICatalogApi), et publie ses propres événements
/// (OrderPlacedIntegrationEvent) sans savoir qui les écoute.
/// </summary>
public static class OrdersModule
{
    /// <summary>Schéma PostgreSQL du module : ses tables ne sont lues que par lui.</summary>
    public const string Schema = "orders";

    public static IServiceCollection AddOrdersModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDatabase<OrdersDbContext>(configuration, Schema);
        services.AddModuleComponents(typeof(OrdersModule).Assembly);
        services.AddAuthorizationBuilder().AddScopePolicy(OrdersPermissions.Write);
        return services;
    }
}
