namespace Lab.Modules.Catalog.Features.ListItems;

/// <summary>Un article tel qu'il apparaît dans la liste.</summary>
internal sealed record ItemSummary(Guid Id, string Title, DateTimeOffset CreatedAt, int OrderedQuantity);
