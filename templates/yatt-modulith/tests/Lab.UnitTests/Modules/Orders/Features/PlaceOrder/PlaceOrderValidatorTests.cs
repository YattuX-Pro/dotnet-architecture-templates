using FluentValidation.TestHelper;
using Lab.Modules.Orders.Domain;
using Lab.Modules.Orders.Features.PlaceOrder;

namespace Lab.UnitTests.Modules.Orders.Features.PlaceOrder;

public sealed class PlaceOrderValidatorTests
{
    private readonly PlaceOrderValidator _validator = new();

    [Fact]
    public void Une_commande_valide_ne_produit_aucune_erreur()
    {
        _validator.TestValidate(new PlaceOrderCommand(Guid.CreateVersion7(), 1)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Un_article_vide_est_refuse()
    {
        _validator.TestValidate(new PlaceOrderCommand(Guid.Empty, 1))
            .ShouldHaveValidationErrorFor(command => command.ItemId)
            .WithErrorMessage("L'article est obligatoire.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Order.MaxQuantity + 1)]
    public void Une_quantite_hors_limites_est_refusee(int quantity)
    {
        _validator.TestValidate(new PlaceOrderCommand(Guid.CreateVersion7(), quantity))
            .ShouldHaveValidationErrorFor(command => command.Quantity);
    }
}
