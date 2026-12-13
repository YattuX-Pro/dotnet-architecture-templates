namespace Lab.Api.Features.Items.CreateItem;

/// <summary>L'élément créé. L'entité du domaine ne sort jamais de la slice.</summary>
public sealed record CreateItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);
