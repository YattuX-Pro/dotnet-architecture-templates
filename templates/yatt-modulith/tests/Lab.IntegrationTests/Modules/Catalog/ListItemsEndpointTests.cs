using System.Net;
using System.Net.Http.Json;
using Lab.IntegrationTests.Fixtures;
using Lab.Modules.Catalog.Features.CreateItem;
using Lab.Modules.Catalog.Features.ListItems;
using Lab.Shared.Pagination;
using Microsoft.AspNetCore.Mvc;

namespace Lab.IntegrationTests.Modules.Catalog;

public sealed class ListItemsEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateWriterClient();

    [Fact]
    public async Task Get_renvoie_les_articles_du_plus_recent_au_plus_ancien_page_par_page()
    {
        var ct = TestContext.Current.CancellationToken;
        var prefix = Guid.NewGuid().ToString("N")[..8];
        foreach (var index in Enumerable.Range(1, 3))
        {
            (await _client.PostAsJsonAsync("/catalog/items", new CreateItemCommand($"{prefix} {index}"), ct)).EnsureSuccessStatusCode();
        }

        var firstPage = await _client.GetFromJsonAsync<PagedResponse<ItemSummary>>("/catalog/items?page=1&pageSize=2", ct);

        firstPage.ShouldNotBeNull();
        firstPage.Items.Count.ShouldBe(2);
        firstPage.Items.Select(item => item.Title).ShouldBe([$"{prefix} 3", $"{prefix} 2"]);
        firstPage.Page.ShouldBe(1);
        firstPage.PageSize.ShouldBe(2);
        firstPage.TotalCount.ShouldBeGreaterThanOrEqualTo(3);
        firstPage.HasNextPage.ShouldBeTrue();

        var secondPage = await _client.GetFromJsonAsync<PagedResponse<ItemSummary>>("/catalog/items?page=2&pageSize=2", ct);
        secondPage.ShouldNotBeNull();
        secondPage.Items.ShouldNotContain(item => firstPage.Items.Any(first => first.Id == item.Id));
    }

    [Fact]
    public async Task Get_est_accessible_sans_jeton()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/catalog/items", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Get_avec_une_taille_de_page_trop_grande_renvoie_400()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.GetAsync($"/catalog/items?pageSize={Paging.MaxPageSize + 1}", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("PageSize");
    }
}
