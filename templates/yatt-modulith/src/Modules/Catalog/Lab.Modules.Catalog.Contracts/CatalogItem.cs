namespace Lab.Modules.Catalog.Contracts;

/// <summary>Un article du catalogue, tel que les autres modules le voient.</summary>
public sealed record CatalogItem(Guid Id, string Title);
