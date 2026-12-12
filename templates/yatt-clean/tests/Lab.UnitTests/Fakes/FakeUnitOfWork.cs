using Lab.Domain.Abstractions;
using Lab.Domain.Items.Repositories;

namespace Lab.UnitTests.Fakes;

/// <summary>
/// Faux Unit of Work : ne touche à aucune base. Il expose des dépôts en mémoire et compte
/// les enregistrements, pour vérifier qu'un cas d'utilisation enregistre une seule fois, ou pas du tout.
/// </summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public InMemoryItemRepository Items { get; } = new();

    IItemRepository IUnitOfWork.Items => Items;

    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.FromResult(1);
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        await operation(cancellationToken);
        await SaveChangesAsync(cancellationToken);
    }
}
