using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Shared.Persistence;

public static class ModuleDatabaseExtensions
{
    /// <summary>
    /// Enregistre le DbContext d'un module. Tous les modules partagent la même base PostgreSQL,
    /// mais chacun a son propre schéma (<paramref name="schema"/>), sa table d'historique des migrations
    /// et son health check : un module ne lit jamais les tables d'un autre.
    /// </summary>
    public static IServiceCollection AddModuleDatabase<TContext>(this IServiceCollection services, IConfiguration configuration, string schema)
        where TContext : DbContext
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("La chaîne de connexion 'ConnectionStrings:Database' est absente.");

        services.AddDbContext<TContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
        services.AddHealthChecks().AddDbContextCheck<TContext>($"database-{schema}");
        services.AddTransient<IModuleDatabaseInitializer, ModuleDatabaseInitializer<TContext>>();

        return services;
    }

    /// <summary>
    /// Crée le schéma de chaque module au démarrage, en développement uniquement. Dans une solution générée,
    /// remplacez cet appel par les migrations EF Core de chaque module (voir docs/persistence.md).
    /// </summary>
    public static async Task InitializeModuleDatabasesAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        foreach (var initializer in scope.ServiceProvider.GetServices<IModuleDatabaseInitializer>())
        {
            await initializer.InitializeAsync(cancellationToken);
        }
    }
}
