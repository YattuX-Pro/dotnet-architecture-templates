using Lab.Domain.Abstractions;
using Lab.Domain.Items.Repositories;
using Lab.Infrastructure.Persistence.Contexts;
using Lab.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Lab.Infrastructure.Persistence.UnitsOfWork;

/// <summary>
/// Implémentation EF Core du Unit of Work. Le DbContext suit déjà toutes les modifications
/// (change tracker) : chaque dépôt est créé ici avec le même DbContext, donc tout ce qu'ils
/// préparent part en un seul SaveChanges.
/// </summary>
internal sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    private ItemRepository? _items;

    // Créé à la première utilisation, puis réutilisé pendant toute la requête.
    public IItemRepository Items => _items ??= new ItemRepository(db);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        // Déjà dans une transaction : on s'y joint, c'est l'appelant qui validera.
        if (db.Database.CurrentTransaction is not null)
        {
            await operation(cancellationToken);
            return;
        }

        // La stratégie d'exécution d'EF Core rejoue tout le bloc si la connexion tombe
        // (quand une stratégie de reconnexion est activée) : la transaction doit donc être ouverte dedans.
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(
            async token =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(token);
                try
                {
                    await operation(token);
                    await db.SaveChangesAsync(token);
                    await transaction.CommitAsync(token);
                }
                catch
                {
                    // Sans Commit, la transaction est annulée à sa libération (rollback).
                    // On oublie aussi les modifications en mémoire pour ne pas les réenregistrer plus tard.
                    db.ChangeTracker.Clear();
                    throw;
                }
            },
            cancellationToken);
    }
}
