using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Common.Persistence.Initializers;

public static class DatabaseInitializer
{
    /// <summary>
    /// Applique les migrations EF Core en attente. Appelé au démarrage en développement uniquement :
    /// en production, les migrations s'appliquent avant le déploiement, par un bundle ou un script SQL
    /// relu (voir docs/persistence.md). Plusieurs instances qui migrent en même temps au démarrage se marcheraient dessus.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
}
