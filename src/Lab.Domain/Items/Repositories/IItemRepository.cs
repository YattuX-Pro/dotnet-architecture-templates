using Lab.Domain.Items.Entities;

namespace Lab.Domain.Items.Repositories;

/// <summary>
/// Port de persistance, déclaré dans le domaine et implémenté dans Infrastructure :
/// la dépendance pointe vers l'intérieur. Le dépôt prépare les modifications sans les
/// enregistrer. On y accède par le Unit of Work (<see cref="Lab.Domain.Abstractions.IUnitOfWork.Items"/>),
/// qui se charge d'enregistrer.
/// </summary>
public interface IItemRepository
{
    Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExistsWithTitleAsync(string title, CancellationToken cancellationToken);

    void Add(Item item);
}
