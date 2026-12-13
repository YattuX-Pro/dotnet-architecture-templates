using System.Diagnostics;
using Lab.Shared.Events;
using Lab.Shared.Health;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Shared.Persistence;

public static class ModuleDatabaseExtensions
{
    /// <summary>
    /// Enregistre le DbContext d'un module. Tous les modules partagent la même base PostgreSQL,
    /// mais chacun a son propre schéma (<paramref name="schema"/>), ses migrations, sa table d'historique,
    /// son health check et sa boîte d'envoi d'événements (outbox) : un module ne lit jamais les tables d'un autre.
    /// </summary>
    public static IServiceCollection AddModuleDatabase<TContext>(this IServiceCollection services, IConfiguration configuration, string schema)
        where TContext : DbContext
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("La chaîne de connexion 'ConnectionStrings:Database' est absente.");

        // EnableRetryOnFailure : une coupure réseau brève ou un basculement de la base est rejoué automatiquement
        // au lieu de remonter en 500. Ne s'applique qu'aux erreurs transitoires (timeouts, connexions perdues).
        services.AddDbContext<TContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql
                .MigrationsHistoryTable("__EFMigrationsHistory", schema)
                .EnableRetryOnFailure()
                // Trace SQL seulement à l'intérieur d'une opération déjà tracée (requête HTTP, livraison d'événement) :
                // sans ce filtre, la lecture de l'outbox chaque seconde remplirait l'outil de traces orphelines.
                .ConfigureDataSource(dataSource => dataSource.ConfigureTracing(tracing =>
                    tracing.ConfigureCommandFilter(_ => Activity.Current is not null)))));
        // Marquée « ready » : la base conditionne /health/ready, pas /health/live.
        services.AddHealthChecks().AddDbContextCheck<TContext>($"database-{schema}", tags: [HealthTags.Ready]);
        services.AddTransient<IModuleDatabaseMigrator, ModuleDatabaseMigrator<TContext>>();
        services.AddOutbox<TContext>();

        return services;
    }

    /// <summary>
    /// Applique les migrations de chaque module. Appelé au démarrage en développement uniquement :
    /// en production, les migrations s'appliquent avant le déploiement (voir docs/persistence.md).
    /// </summary>
    public static async Task MigrateModuleDatabasesAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        foreach (var migrator in scope.ServiceProvider.GetServices<IModuleDatabaseMigrator>())
        {
            await migrator.MigrateAsync(cancellationToken);
        }
    }
}
