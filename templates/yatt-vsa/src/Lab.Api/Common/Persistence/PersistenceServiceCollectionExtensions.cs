using Lab.Api.Common.Observability;
using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Common.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("La chaîne de connexion 'ConnectionStrings:Database' est absente.");

        // Scoped : un AppDbContext par requête HTTP, partagé par le handler et ses éventuels services.
        // EnableRetryOnFailure : une coupure réseau brève ou un basculement de la base est rejoué automatiquement
        // au lieu de remonter en 500. Ne s'applique qu'aux erreurs transitoires (timeouts, connexions perdues).
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.EnableRetryOnFailure()));

        // Marquée « ready » : la base conditionne /health/ready, pas /health/live.
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database", tags: [HealthEndpoints.ReadyTag]);

        return services;
    }
}
