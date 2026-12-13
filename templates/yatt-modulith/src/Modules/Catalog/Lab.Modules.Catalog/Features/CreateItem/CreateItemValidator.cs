using FluentValidation;
using Lab.Modules.Catalog.Domain;

namespace Lab.Modules.Catalog.Features.CreateItem;

/// <summary>
/// Règles de forme, vérifiées par ValidationBehavior avant le handler : toutes les erreurs d'un coup, champ par champ.
/// L'entité <see cref="Item"/> garde ses propres règles : le domaine reste protégé même sans ce validateur.
/// </summary>
internal sealed class CreateItemValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty().WithMessage("Le titre est obligatoire.")
            .MaximumLength(Item.TitleMaxLength).WithMessage($"Le titre ne doit pas dépasser {Item.TitleMaxLength} caractères.");
    }
}
