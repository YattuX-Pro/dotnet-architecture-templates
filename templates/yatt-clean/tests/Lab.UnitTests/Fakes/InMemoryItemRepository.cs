using Lab.Domain.Items.Entities;
using Lab.Domain.Items.Repositories;

namespace Lab.UnitTests.Fakes;

/// <summary>
/// Faux dépôt en mémoire : remplace l'infrastructure sans toucher ni au domaine ni aux cas d'utilisation.
/// Comme le vrai dépôt, il n'enregistre rien lui-même : il est exposé par <see cref="FakeUnitOfWork"/>.
/// </summary>
internal sealed class InMemoryItemRepository : IItemRepository
{
    public List<Item> All { get; } = [];

    public Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(All.SingleOrDefault(item => item.Id == id));

    public Task<bool> ExistsWithTitleAsync(string title, CancellationToken cancellationToken) =>
        Task.FromResult(All.Exists(item => item.Title == title));

    public void Add(Item item) => All.Add(item);
}
