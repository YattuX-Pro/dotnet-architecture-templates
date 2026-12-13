using System.Net;
using System.Net.Http.Json;
using Lab.IntegrationTests.Fixtures;
using Lab.Modules.Catalog.Features.CreateItem;
using Lab.Modules.Orders.Features.GetOrder;
using Lab.Modules.Orders.Features.PlaceOrder;
using Microsoft.AspNetCore.Mvc;

namespace Lab.IntegrationTests.Modules.Orders;

// Le module Orders de bout en bout, y compris son appel au module Catalog par ICatalogApi.
public sealed class OrdersEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Les écritures exigent un jeton avec le scope du module ; les lectures sont publiques.
    private readonly HttpClient _client = factory.CreateWriterClient();

    [Fact]
    public async Task Commander_un_article_du_catalogue_enregistre_la_commande_avec_son_titre()
    {
        var ct = TestContext.Current.CancellationToken;
        var item = await CreateItemAsync($"Article {Guid.NewGuid()}", ct);

        var placed = await _client.PostAsJsonAsync("/orders", new PlaceOrderCommand(item.Id, 2), ct);

        placed.StatusCode.ShouldBe(HttpStatusCode.Created);
        var order = await placed.Content.ReadFromJsonAsync<PlaceOrderResponse>(ct);
        order.ShouldNotBeNull();
        placed.Headers.Location.ShouldBe(new Uri($"/orders/{order.Id}", UriKind.Relative));

        var fetched = await _client.GetFromJsonAsync<GetOrderResponse>($"/orders/{order.Id}", ct);
        fetched.ShouldNotBeNull();
        fetched.ItemId.ShouldBe(item.Id);
        fetched.ItemTitle.ShouldBe(item.Title);
        fetched.Quantity.ShouldBe(2);
    }

    [Fact]
    public async Task Commander_un_article_inconnu_renvoie_400_ProblemDetails()
    {
        var ct = TestContext.Current.CancellationToken;
        var unknown = Guid.NewGuid();

        var response = await _client.PostAsJsonAsync("/orders", new PlaceOrderCommand(unknown, 1), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Detail.ShouldBe($"L'article « {unknown} » n'existe pas dans le catalogue.");
    }

    [Fact]
    public async Task Une_quantite_nulle_renvoie_400_avec_l_erreur_par_champ()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostAsJsonAsync("/orders", new PlaceOrderCommand(Guid.NewGuid(), 0), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("Quantity");
    }

    [Fact]
    public async Task Une_commande_inconnue_renvoie_404_ProblemDetails()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();

        var response = await _client.GetAsync($"/orders/{id}", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Detail.ShouldBe($"Order « {id} » est introuvable.");
    }

    [Fact]
    public async Task Chaque_module_a_ses_tables_dans_son_propre_schema()
    {
        var ct = TestContext.Current.CancellationToken;
        var item = await CreateItemAsync($"Article {Guid.NewGuid()}", ct);
        (await _client.PostAsJsonAsync("/orders", new PlaceOrderCommand(item.Id, 1), ct)).EnsureSuccessStatusCode();

        var tables = await factory.QueryTablesAsync(ct);

        tables.ShouldContain("catalog.items");
        tables.ShouldContain("orders.orders");
        // Chaque module a sa propre outbox, sa propre inbox et son propre historique de migrations.
        foreach (var schema in new[] { "catalog", "orders" })
        {
            tables.ShouldContain($"{schema}.outbox_messages");
            tables.ShouldContain($"{schema}.inbox_messages");
            tables.ShouldContain($"{schema}.__EFMigrationsHistory");
        }
    }

    private async Task<CreateItemResponse> CreateItemAsync(string title, CancellationToken ct)
    {
        var response = await _client.PostAsJsonAsync("/catalog/items", new CreateItemCommand(title), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateItemResponse>(ct)).ShouldNotBeNull();
    }
}
