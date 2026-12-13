using Lab.Domain.Items.Repositories;

namespace Lab.Domain.Abstractions;

/// <summary>
/// Unit of Work : point d'entrée unique vers la persistance pour un cas d'utilisation.
/// Il regroupe tous les dépôts (qui préparent les modifications en mémoire) et les enregistre
/// en une seule fois avec <see cref="SaveChangesAsync"/>. Les services n'injectent que cette
/// interface. Port commun à toutes les fonctionnalités, implémenté dans Infrastructure.
/// </summary>
/// <remarks>
/// Nouvelle fonctionnalité avec un dépôt (par exemple IProjectRepository) : ajoutez ici une
/// propriété <c>IProjectRepository Projects { get; }</c>, puis implémentez-la dans UnitOfWork.
/// </remarks>
public interface IUnitOfWork
{
    /// <summary>Dépôt des éléments. Tous les dépôts partagent la même session de base.</summary>
    IItemRepository Items { get; }

    /// <summary>
    /// Enregistre en base, en une seule transaction, tout ce que les dépôts ont préparé.
    /// Renvoie le nombre de lignes écrites.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Exécute <paramref name="operation"/> dans une transaction explicite, puis enregistre et valide.
    /// Si l'opération lève une exception, rien n'est écrit (rollback). Utile quand un cas
    /// d'utilisation doit appeler <see cref="SaveChangesAsync"/> plusieurs fois, par exemple pour
    /// obtenir une valeur générée par la base, tout en restant « tout ou rien ».
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken);
}
