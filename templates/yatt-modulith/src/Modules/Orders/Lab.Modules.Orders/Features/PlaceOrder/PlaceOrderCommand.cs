using Lab.Shared.Messaging;

namespace Lab.Modules.Orders.Features.PlaceOrder;

/// <summary>Corps JSON de <c>POST /orders</c>.</summary>
internal sealed record PlaceOrderCommand(Guid ItemId, int Quantity) : IRequest<PlaceOrderResponse>;
