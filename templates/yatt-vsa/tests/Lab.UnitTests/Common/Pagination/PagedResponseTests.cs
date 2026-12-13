using Lab.Api.Common.Pagination;

namespace Lab.UnitTests.Common.Pagination;

public sealed class PagedResponseTests
{
    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(1, 20, 1)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    public void TotalPages_arrondit_a_la_page_superieure(int totalCount, int pageSize, int expected)
    {
        new PagedResponse<int>([], 1, pageSize, totalCount).TotalPages.ShouldBe(expected);
    }

    [Fact]
    public void HasNextPage_est_faux_sur_la_derniere_page()
    {
        new PagedResponse<int>([], 2, 20, 40).HasNextPage.ShouldBeFalse();
        new PagedResponse<int>([], 1, 20, 40).HasNextPage.ShouldBeTrue();
    }
}
