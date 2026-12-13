namespace Lab.Shared.Persistence;

/// <summary>Applique les migrations EF Core en attente d'un module.</summary>
public interface IModuleDatabaseMigrator
{
    Task MigrateAsync(CancellationToken cancellationToken);
}
