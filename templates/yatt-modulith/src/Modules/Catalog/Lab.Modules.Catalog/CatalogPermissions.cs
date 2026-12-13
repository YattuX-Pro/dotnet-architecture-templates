namespace Lab.Modules.Catalog;

/// <summary>
/// Les permissions du module, exprimées en scopes OAuth (<c>module:action</c>). Le module déclare lui-même
/// ses politiques dans <see cref="CatalogModule.AddCatalogModule"/> : l'hôte n'a pas à les connaître.
/// </summary>
internal static class CatalogPermissions
{
    /// <summary>Créer ou modifier des articles du catalogue.</summary>
    public const string Write = "catalog:write";
}
