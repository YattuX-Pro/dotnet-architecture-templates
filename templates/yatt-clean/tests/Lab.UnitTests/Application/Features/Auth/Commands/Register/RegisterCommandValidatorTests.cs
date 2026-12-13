using Lab.Application.Features.Auth.Commands.Register;

namespace Lab.UnitTests.Application.Features.Auth.Commands.Register;

public sealed class RegisterCommandValidatorTests
{
    private readonly RegisterCommandValidator _validator = new();

    [Fact]
    public void Une_commande_complete_est_valide() =>
        _validator.Validate(new RegisterCommand("ada@lab.dev", "Motdepasse1")).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("", "L'adresse e-mail est obligatoire.")]
    [InlineData("pas-une-adresse", "L'adresse e-mail n'est pas valide.")]
    public void Une_adresse_absente_ou_invalide_est_refusee(string email, string message)
    {
        var result = _validator.Validate(new RegisterCommand(email, "Motdepasse1"));

        result.Errors.ShouldContain(error => error.PropertyName == "Email" && error.ErrorMessage == message);
    }

    [Fact]
    public void Un_mot_de_passe_vide_est_refuse()
    {
        var result = _validator.Validate(new RegisterCommand("ada@lab.dev", ""));

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Le mot de passe est obligatoire.");
    }
}
