namespace Lab.Modules.Orders.Features.PlaceOrder;

/// <summary>La commande enregistrée.</summary>
internal sealed record PlaceOrderResponse(Guid Id, Guid ItemId, string ItemTitle, int Quantity, DateTimeOffset PlacedAt);
