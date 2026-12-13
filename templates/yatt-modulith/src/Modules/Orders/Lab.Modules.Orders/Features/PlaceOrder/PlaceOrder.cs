using FluentValidation;
using Lab.Modules.Catalog.Contracts;
using Lab.Modules.Orders.Domain;
using Lab.Modules.Orders.Persistence;
using Lab.Shared.Endpoints;
using Lab.Shared.Exceptions;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Lab.Modules.Orders.Features.PlaceOrder;

// Slice « passer une commande » : elle interroge le module Catalog par son contrat (ICatalogApi),
// puis enregistre la commande dans le schéma du module Orders.

/// <summary>Corps JSON de <c>POST /orders</c>.</summary>
internal sealed record PlaceOrderCommand(Guid ItemId, int Quantity) : IRequest<PlaceOrderResponse>;

/// <summary>La commande enregistrée.</summary>
internal sealed record PlaceOrderResponse(Guid Id, Guid ItemId, string ItemTitle, int Quantity, DateTimeOffset PlacedAt);

internal sealed class PlaceOrderValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderValidator()
    {
        RuleFor(command => command.ItemId)
            .NotEmpty().WithMessage("L'article est obligatoire.");
        RuleFor(command => command.Quantity)
            .InclusiveBetween(1, Order.MaxQuantity).WithMessage($"La quantité doit être comprise entre 1 et {Order.MaxQuantity}.");
    }
}

/// <summary>
/// Vérifie que l'article existe dans le catalogue (sinon <see cref="DomainException"/>, 400),
/// puis enregistre la commande avec une copie de son titre.
/// </summary>
internal sealed class PlaceOrderHandler(OrdersDbContext db, ICatalogApi catalog, TimeProvider clock)
    : IRequestHandler<PlaceOrderCommand, PlaceOrderResponse>
{
    public async Task<PlaceOrderResponse> HandleAsync(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await catalog.GetItemAsync(request.ItemId, cancellationToken)
            ?? throw new DomainException($"L'article « {request.ItemId} » n'existe pas dans le catalogue.");

        var order = Order.Place(item.Id, item.Title, request.Quantity, clock.GetUtcNow());
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        return new PlaceOrderResponse(order.Id, order.ItemId, order.ItemTitle, order.Quantity, order.PlacedAt);
    }
}

/// <summary><c>POST /orders</c> : 201 avec la commande et son adresse.</summary>
internal sealed class PlaceOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/orders", async (PlaceOrderCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var order = await sender.SendAsync(command, cancellationToken);
                return TypedResults.Created($"/orders/{order.Id}", order);
            })
            .WithName("PlaceOrder")
            .WithTags("Orders");
}
