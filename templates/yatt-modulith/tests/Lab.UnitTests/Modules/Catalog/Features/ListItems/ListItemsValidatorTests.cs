using FluentValidation.TestHelper;
using Lab.Modules.Catalog.Features.ListItems;
using Lab.Shared.Pagination;

namespace Lab.UnitTests.Modules.Catalog.Features.ListItems;

public sealed class ListItemsValidatorTests
{
    private readonly ListItemsValidator _validator = new();

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, Paging.DefaultPageSize)]
    [InlineData(50, Paging.MaxPageSize)]
    public void Une_pagination_dans_les_bornes_est_acceptee(int page, int pageSize)
    {
        _validator.TestValidate(new ListItemsQuery(page, pageSize)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Une_page_inferieure_a_1_est_refusee(int page)
    {
        _validator.TestValidate(new ListItemsQuery(page))
            .ShouldHaveValidationErrorFor(query => query.Page)
            .WithErrorMessage("La page commence à 1.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Paging.MaxPageSize + 1)]
    public void Une_taille_de_page_hors_bornes_est_refusee(int pageSize)
    {
        _validator.TestValidate(new ListItemsQuery(1, pageSize))
            .ShouldHaveValidationErrorFor(query => query.PageSize);
    }
}
