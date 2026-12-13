using FluentValidation.TestHelper;
using Lab.Modules.Catalog.Domain;
using Lab.Modules.Catalog.Features.CreateItem;

namespace Lab.UnitTests.Modules.Catalog.Features.CreateItem;

// TestValidate (FluentValidation.TestHelper) vérifie les règles une par une, sans pipeline ni handler.
public sealed class CreateItemValidatorTests
{
    private readonly CreateItemValidator _validator = new();

    [Fact]
    public void Un_titre_correct_est_accepte()
    {
        _validator.TestValidate(new CreateItemCommand("Lab 01")).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_titre_vide_est_refuse(string title)
    {
        _validator.TestValidate(new CreateItemCommand(title))
            .ShouldHaveValidationErrorFor(command => command.Title)
            .WithErrorMessage("Le titre est obligatoire.");
    }

    [Fact]
    public void Un_titre_trop_long_est_refuse()
    {
        var title = new string('a', Item.TitleMaxLength + 1);

        _validator.TestValidate(new CreateItemCommand(title)).ShouldHaveValidationErrorFor(command => command.Title);
    }
}
