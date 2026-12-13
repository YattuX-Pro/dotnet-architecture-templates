namespace Lab.Modules.Catalog.Features.GetItem;

/// <summary>L'élément demandé.</summary>
/// <param name="OrderedQuantity">Quantité totale commandée, tenue à jour par les événements du module Orders.</param>
internal sealed record GetItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt, int OrderedQuantity);
