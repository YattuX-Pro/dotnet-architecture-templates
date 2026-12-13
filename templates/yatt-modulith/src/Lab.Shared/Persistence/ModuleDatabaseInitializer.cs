using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Lab.Shared.Persistence;

/// <summary>
/// EnsureCreated ne crée rien dès que la base contient une table : il ne convient pas à plusieurs DbContext
/// sur la même base. Cet initialiseur crée les tables d'un module seulement si son schéma est absent.
/// </summary>
internal sealed class ModuleDatabaseInitializer<TContext>(TContext db) : IModuleDatabaseInitializer
    where TContext : DbContext
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var schema = db.Model.GetDefaultSchema()
            ?? throw new InvalidOperationException($"{typeof(TContext).Name} doit définir son schéma avec HasDefaultSchema.");
        var creator = db.GetService<IRelationalDatabaseCreator>();

        if (!await creator.ExistsAsync(cancellationToken))
        {
            await creator.CreateAsync(cancellationToken);
        }

        var schemaExists = await db.Database
            .SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM information_schema.schemata WHERE schema_name = {schema}) AS \"Value\"")
            .SingleAsync(cancellationToken);
        if (!schemaExists)
        {
            await creator.CreateTablesAsync(cancellationToken);
        }
    }
}
