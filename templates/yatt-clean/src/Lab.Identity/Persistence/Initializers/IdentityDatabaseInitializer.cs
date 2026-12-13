using Lab.Identity.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Identity.Persistence.Initializers;

public static class IdentityDatabaseInitializer
{
    /// <summary>
    /// Applique les migrations en attente d'<see cref="AppIdentityDbContext"/>. Même règle que pour AppDbContext :
    /// au démarrage en développement uniquement, avant le déploiement ailleurs (voir docs/authentication.md).
    /// </summary>
    public static async Task MigrateIdentityDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
        await db.Database.MigrateAsync();
    }
}
