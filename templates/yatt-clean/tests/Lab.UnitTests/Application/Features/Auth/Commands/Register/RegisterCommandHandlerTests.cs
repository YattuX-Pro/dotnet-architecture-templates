using FluentValidation;
using Lab.Application.Authentication.Models;
using Lab.Application.Features.Auth.Commands.Register;
using Lab.Domain.Exceptions;
using Lab.UnitTests.Fakes;

namespace Lab.UnitTests.Application.Features.Auth.Commands.Register;

public sealed class RegisterCommandHandlerTests
{
    private readonly FakeIdentityService _identity = new();

    [Fact]
    public async Task HandleAsync_cree_le_compte_et_renvoie_son_identifiant()
    {
        var handler = new RegisterCommandHandler(_identity);

        var response = await handler.HandleAsync(new RegisterCommand("  ada@lab.dev ", "Motdepasse1"), TestContext.Current.CancellationToken);

        response.Email.ShouldBe("ada@lab.dev"); // espaces retirés
        (await _identity.FindByIdAsync(response.Id, TestContext.Current.CancellationToken)).ShouldNotBeNull();
    }

    [Fact]
    public async Task HandleAsync_leve_ConflictException_si_l_adresse_est_deja_utilisee()
    {
        _identity.Add("ada@lab.dev", "Motdepasse1");
        var handler = new RegisterCommandHandler(_identity);

        var exception = await Should.ThrowAsync<ConflictException>(
            () => handler.HandleAsync(new RegisterCommand("ada@lab.dev", "Autre1motdepasse"), TestContext.Current.CancellationToken));

        exception.Message.ShouldBe("Un compte existe déjà pour l'adresse « ada@lab.dev ».");
    }

    [Fact]
    public async Task HandleAsync_leve_ValidationException_sur_Password_si_le_mot_de_passe_est_trop_faible()
    {
        _identity.NextRegistration = RegistrationResult.InvalidPassword(["Trop court.", "Il manque un chiffre."]);
        var handler = new RegisterCommandHandler(_identity);

        var exception = await Should.ThrowAsync<ValidationException>(
            () => handler.HandleAsync(new RegisterCommand("ada@lab.dev", "abc"), TestContext.Current.CancellationToken));

        exception.Errors.Select(error => (error.PropertyName, error.ErrorMessage)).ShouldBe(
        [
            ("Password", "Trop court."),
            ("Password", "Il manque un chiffre."),
        ]);
    }

    [Fact]
    public void ToString_ne_revele_jamais_le_mot_de_passe()
    {
        var text = new RegisterCommand("ada@lab.dev", "Secret123").ToString();

        text.ShouldNotContain("Secret123");
        text.ShouldContain("ada@lab.dev");
    }
}
