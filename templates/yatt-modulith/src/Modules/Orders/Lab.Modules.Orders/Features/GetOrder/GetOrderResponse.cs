namespace Lab.Modules.Orders.Features.GetOrder;

/// <summary>La commande demandée.</summary>
internal sealed record GetOrderResponse(Guid Id, Guid ItemId, string ItemTitle, int Quantity, DateTimeOffset PlacedAt);
