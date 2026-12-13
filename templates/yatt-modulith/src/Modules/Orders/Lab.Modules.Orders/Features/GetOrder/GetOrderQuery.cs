using Lab.Shared.Messaging;

namespace Lab.Modules.Orders.Features.GetOrder;

/// <summary>Identifiant lu dans la route de <c>GET /orders/{id}</c>.</summary>
internal sealed record GetOrderQuery(Guid Id) : IRequest<GetOrderResponse>;
