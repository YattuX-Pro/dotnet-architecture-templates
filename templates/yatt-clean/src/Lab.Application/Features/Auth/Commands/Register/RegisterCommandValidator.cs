using FluentValidation;

namespace Lab.Application.Features.Auth.Commands.Register;

/// <summary>
/// Règles de forme de <see cref="RegisterCommand"/>. Les règles de robustesse du mot de passe (longueur, chiffre…)
/// ne sont pas répétées ici : ASP.NET Core Identity les applique, et le handler renvoie ses erreurs champ par champ.
/// </summary>
public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public const int EmailMaxLength = 256;

    public RegisterCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty().WithMessage("L'adresse e-mail est obligatoire.")
            .EmailAddress().WithMessage("L'adresse e-mail n'est pas valide.")
            .MaximumLength(EmailMaxLength).WithMessage($"L'adresse e-mail ne doit pas dépasser {EmailMaxLength} caractères.");

        RuleFor(command => command.Password)
            .NotEmpty().WithMessage("Le mot de passe est obligatoire.");
    }
}
