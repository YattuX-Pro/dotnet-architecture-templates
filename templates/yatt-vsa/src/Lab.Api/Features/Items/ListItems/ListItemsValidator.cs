using FluentValidation;
using Lab.Api.Common.Pagination;

namespace Lab.Api.Features.Items.ListItems;

/// <summary>Bornes de pagination : 400 au lieu d'une requête qui lirait toute la table.</summary>
public sealed class ListItemsValidator : AbstractValidator<ListItemsQuery>
{
    public ListItemsValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1).WithMessage("La page commence à 1.");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, Paging.MaxPageSize).WithMessage($"La taille de page doit être comprise entre 1 et {Paging.MaxPageSize}.");
    }
}
