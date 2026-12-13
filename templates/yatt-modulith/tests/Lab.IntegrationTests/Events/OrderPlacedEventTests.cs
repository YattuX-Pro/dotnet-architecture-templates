using System.Net.Http.Json;
using Lab.IntegrationTests.Fixtures;
using Lab.Modules.Catalog.Features.CreateItem;
using Lab.Modules.Catalog.Features.GetItem;
using Lab.Modules.Catalog.IntegrationEvents;
using Lab.Modules.Catalog.Persistence;
using Lab.Modules.Orders.Contracts;
using Lab.Modules.Orders.Features.PlaceOrder;
using Lab.Shared.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Lab.IntegrationTests.Events;

// Le parcours complet d'un événement entre modules :
// Orders enregistre la commande et l'événement (même transaction) → l'outbox le livre → Catalog met à jour l'article.
public sealed class OrderPlacedEventTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateWriterClient();

    [Fact]
    public async Task Une_commande_met_a_jour_la_quantite_commandee_dans_le_catalogue()
    {
        var ct = TestContext.Current.CancellationToken;
        var item = await CreateItemAsync(ct);

        (await _client.PostAsJsonAsync("/orders", new PlaceOrderCommand(item.Id, 2), ct)).EnsureSuccessStatusCode();
        (await _client.PostAsJsonAsync("/orders", new PlaceOrderCommand(item.Id, 3), ct)).EnsureSuccessStatusCode();

        var updated = await Eventually.GetAsync(
            () => _client.GetFromJsonAsync<GetItemResponse>($"/catalog/items/{item.Id}", ct)!,
            response => response!.OrderedQuantity == 5);
        updated!.OrderedQuantity.ShouldBe(5);
    }

    [Fact]
    public async Task L_evenement_est_marque_comme_livre_dans_l_outbox_d_Orders()
    {
        var ct = TestContext.Current.CancellationToken;
        var item = await CreateItemAsync(ct);
        (await _client.PostAsJsonAsync("/orders", new PlaceOrderCommand(item.Id, 1), ct)).EnsureSuccessStatusCode();

        var processed = await Eventually.GetAsync(
            () => CountAsync($"SELECT count(*) FROM orders.outbox_messages WHERE \"Content\"->>'itemId' = '{item.Id}' AND \"ProcessedAt\" IS NOT NULL", ct),
            count => count == 1);

        processed.ShouldBe(1);
    }

    [Fact]
    public async Task Un_evenement_livre_deux_fois_n_est_compte_qu_une_fois()
    {
        var ct = TestContext.Current.CancellationToken;
        var item = await CreateItemAsync(ct);
        var integrationEvent = new OrderPlacedIntegrationEvent(Guid.NewGuid(), item.Id, 4, DateTimeOffset.UtcNow);
        var context = new IntegrationEventContext(Guid.NewGuid(), DateTimeOffset.UtcNow);

        // Simule une nouvelle tentative de l'outbox : le même message (même identifiant) arrive deux fois.
        foreach (var _ in Enumerable.Range(0, 2))
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetServices<IIntegrationEventHandler<OrderPlacedIntegrationEvent>>()
                .OfType<OrderPlacedHandler>()
                .Single();
            await handler.HandleAsync(integrationEvent, context, ct);
        }

        await using var check = factory.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<CatalogDbContext>();
        (await db.Items.AsNoTracking().SingleAsync(i => i.Id == item.Id, ct)).OrderedQuantity.ShouldBe(4);
        (await db.Set<InboxMessage>().CountAsync(message => message.MessageId == context.MessageId, ct)).ShouldBe(1);
    }

    private async Task<CreateItemResponse> CreateItemAsync(CancellationToken ct)
    {
        var response = await _client.PostAsJsonAsync("/catalog/items", new CreateItemCommand($"Article {Guid.NewGuid()}"), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateItemResponse>(ct)).ShouldNotBeNull();
    }

    private async Task<long> CountAsync(string sql, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync(ct))!;
    }
}
