using System.Net.Http.Json;
using Lab.IntegrationTests.Fixtures;
using Lab.Modules.Catalog.Features.CreateItem;
using Lab.Modules.Orders.Contracts;
using Lab.Modules.Orders.Features.PlaceOrder;
using Lab.Shared.Events;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Lab.IntegrationTests.Events;

/// <summary>Une API avec, en plus, un abonné à OrderPlaced qui échoue toujours, et deux tentatives au plus.</summary>
public sealed class FailingSubscriberApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Outbox:MaxAttempts", "2");
        builder.ConfigureTestServices(services =>
            services.AddScoped<IIntegrationEventHandler<OrderPlacedIntegrationEvent>, AlwaysFailingHandler>());
    }

    private sealed class AlwaysFailingHandler : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
    {
        public Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Service de notification indisponible.");
    }
}

// Quand un abonné échoue, l'événement n'est pas perdu : il est retenté, puis mis de côté avec son erreur.
public sealed class OutboxRetryTests(FailingSubscriberApiFactory factory) : IClassFixture<FailingSubscriberApiFactory>
{
    [Fact]
    public async Task Un_evenement_en_echec_est_retente_puis_garde_avec_son_erreur()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = factory.CreateWriterClient();
        var created = await client.PostAsJsonAsync("/catalog/items", new CreateItemCommand($"Article {Guid.NewGuid()}"), ct);
        var item = (await created.Content.ReadFromJsonAsync<CreateItemResponse>(ct)).ShouldNotBeNull();

        (await client.PostAsJsonAsync("/orders", new PlaceOrderCommand(item.Id, 1), ct)).EnsureSuccessStatusCode();

        var (attempts, processed, error) = await Eventually.GetAsync(
            () => ReadOutboxAsync(item.Id, ct),
            row => row.Attempts == 2);
        attempts.ShouldBe(2);
        processed.ShouldBeFalse("Un événement dont un abonné échoue n'est jamais marqué comme livré.");
        error.ShouldBe("InvalidOperationException: Service de notification indisponible.");
    }

    private async Task<(int Attempts, bool Processed, string? Error)> ReadOutboxAsync(Guid itemId, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(
            $"SELECT \"Attempts\", \"ProcessedAt\" IS NOT NULL, \"Error\" FROM orders.outbox_messages WHERE \"Content\"->>'itemId' = '{itemId}'",
            connection);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? (reader.GetInt32(0), reader.GetBoolean(1), reader.IsDBNull(2) ? null : reader.GetString(2))
            : (0, false, null);
    }
}
