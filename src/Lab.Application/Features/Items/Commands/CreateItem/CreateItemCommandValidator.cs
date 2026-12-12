using FluentValidation;
using Lab.Domain.Items.Entities;

namespace Lab.Application.Features.Items.Commands.CreateItem;

/// <summary>
/// Règles de forme de <see cref="CreateItemCommand"/>, vérifiées par ValidationBehavior avant le handler.
/// Elles renvoient toutes les erreurs d'un coup, champ par champ, pour aider le client à corriger.
/// L'entité Item garde ses propres règles : le domaine reste protégé même sans ce validateur.
/// </summary>
public sealed class CreateItemCommandValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty().WithMessage("Le titre est obligatoire.")
            .MaximumLength(Item.TitleMaxLength).WithMessage($"Le titre ne doit pas dépasser {Item.TitleMaxLength} caractères.");
    }
}
