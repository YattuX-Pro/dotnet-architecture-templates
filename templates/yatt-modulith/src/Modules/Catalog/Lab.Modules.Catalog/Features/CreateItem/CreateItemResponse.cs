namespace Lab.Modules.Catalog.Features.CreateItem;

/// <summary>L'élément créé. L'entité du domaine ne sort jamais de la slice.</summary>
internal sealed record CreateItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);
