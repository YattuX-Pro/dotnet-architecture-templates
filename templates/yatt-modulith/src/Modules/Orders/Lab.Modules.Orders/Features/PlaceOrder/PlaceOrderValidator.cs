using FluentValidation;
using Lab.Modules.Orders.Domain;

namespace Lab.Modules.Orders.Features.PlaceOrder;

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
