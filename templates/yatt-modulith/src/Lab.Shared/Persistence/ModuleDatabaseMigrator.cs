using Microsoft.EntityFrameworkCore;

namespace Lab.Shared.Persistence;

/// <summary>
/// Applique les migrations d'un module. Chaque module a ses propres migrations et sa propre table d'historique
/// (<c>&lt;schéma&gt;.__EFMigrationsHistory</c>) : les modules évoluent sans se marcher dessus.
/// </summary>
internal sealed class ModuleDatabaseMigrator<TContext>(TContext db) : IModuleDatabaseMigrator
    where TContext : DbContext
{
    public Task MigrateAsync(CancellationToken cancellationToken) => db.Database.MigrateAsync(cancellationToken);
}
