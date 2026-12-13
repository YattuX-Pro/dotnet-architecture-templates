using FluentValidation;

namespace Lab.Application.Features.Auth.Commands.Login;

/// <summary>Règles de forme de <see cref="LoginCommand"/> : les deux champs sont obligatoires, rien de plus.</summary>
public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().WithMessage("L'adresse e-mail est obligatoire.");
        RuleFor(command => command.Password).NotEmpty().WithMessage("Le mot de passe est obligatoire.");
    }
}
