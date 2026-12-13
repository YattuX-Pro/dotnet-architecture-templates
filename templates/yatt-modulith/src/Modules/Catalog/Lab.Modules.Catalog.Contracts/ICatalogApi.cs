namespace Lab.Modules.Catalog.Contracts;

/// <summary>
/// Ce que le module Catalog offre aux autres modules. C'est le seul moyen d'accéder à ses données :
/// aucun autre module ne lit ses tables ni ne référence ses types internes.
/// </summary>
public interface ICatalogApi
{
    /// <summary>L'article demandé, ou <c>null</c> s'il n'existe pas.</summary>
    Task<CatalogItem?> GetItemAsync(Guid id, CancellationToken cancellationToken);
}
