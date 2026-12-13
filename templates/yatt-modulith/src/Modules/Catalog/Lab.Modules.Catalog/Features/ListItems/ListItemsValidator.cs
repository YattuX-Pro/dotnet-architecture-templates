using FluentValidation;
using Lab.Shared.Pagination;

namespace Lab.Modules.Catalog.Features.ListItems;

/// <summary>Bornes de pagination : 400 au lieu d'une requête qui lirait toute la table.</summary>
internal sealed class ListItemsValidator : AbstractValidator<ListItemsQuery>
{
    public ListItemsValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1).WithMessage("La page commence à 1.");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, Paging.MaxPageSize).WithMessage($"La taille de page doit être comprise entre 1 et {Paging.MaxPageSize}.");
    }
}
