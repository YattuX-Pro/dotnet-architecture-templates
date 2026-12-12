using Lab.Infrastructure.Persistence.Contexts;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Infrastructure.Persistence.Initializers;

public static class DatabaseInitializer
{
    /// <summary>
    /// Crée le schéma au démarrage, en développement uniquement. Dans une solution générée, remplacez cet appel
    /// par la première migration EF Core (voir docs/persistence.md).
    /// </summary>
    public static async Task EnsureDatabaseCreatedAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
    }
}
