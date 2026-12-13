namespace Lab.Api.Features.Items.ListItems;

/// <summary>Un élément tel qu'il apparaît dans la liste (le DTO d'une ligne de la page).</summary>
public sealed record ItemSummary(Guid Id, string Title, DateTimeOffset CreatedAt);
