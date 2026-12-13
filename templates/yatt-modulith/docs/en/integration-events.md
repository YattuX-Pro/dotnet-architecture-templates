# Integration events

[Français](../integration-events.md) | **English**

Modules talk to each other in two ways. This document covers the second one: **integration events**, delivered reliably by an **outbox** and made idempotent by an **inbox**. The decisions are recorded in [ADR-0004](../adr/0004-integration-events-with-outbox.md).

| Style | Mechanism | When to use it | Example |
| --- | --- | --- | --- |
| Synchronous | Interface from the Contracts project (`ICatalogApi`) | The answer decides the current request | Orders checks that the item exists before accepting the order |
| Asynchronous | Integration event (`OrderPlacedIntegrationEvent`) | Tell other modules about a fact, without waiting for or depending on them | Catalog updates the item's ordered quantity |

With an event, the publishing module does not know its subscribers: adding a subscriber does not change Orders.

## The life of an event

```mermaid
sequenceDiagram
    participant C as Client
    participant O as PlaceOrderHandler (Orders)
    participant DB as PostgreSQL
    participant P as OutboxProcessor (Orders)
    participant H as OrderPlacedHandler (Catalog)
    C->>O: POST /orders
    O->>DB: one transaction: orders.orders + orders.outbox_messages
    O-->>C: 201 Created
    loop every second
        P->>DB: reads pending messages (FOR UPDATE SKIP LOCKED)
        P->>H: HandleAsync(OrderPlacedIntegrationEvent)
        H->>DB: one transaction: catalog.items + catalog.inbox_messages
        P->>DB: marks the message as delivered
    end
```

1. **Publish.** The handler adds the event to its module's `DbContext` with `db.AddIntegrationEvent(...)`, then calls `SaveChangesAsync` as usual. The order and the event are written **in the same transaction**, in `orders.outbox_messages`.
2. **Deliver.** [`OutboxProcessor`](../../src/Lab.Shared/Events/OutboxProcessor.cs), one background task per module, reads the outbox at a regular interval. [`OutboxDispatcher`](../../src/Lab.Shared/Events/OutboxDispatcher.cs) deserializes each message and calls every subscribed handler, in a dedicated dependency injection scope.
3. **Handle.** The Catalog handler updates the item. Its base class also records a row in `catalog.inbox_messages`, in the same transaction.
4. **Mark.** When every handler succeeded, the message gets its `ProcessedAt` date. Otherwise it keeps its error and is retried.

## Why an outbox

Without an outbox, the handler would save the order and then send the event. If the application stops in between, the order exists and the event is lost. In the other order, the event goes out for an order that was never saved.

With the outbox, the event is a row in the same transaction as the order: **no order without its event, no event without its order**. Delivery happens afterwards, as many times as needed, even after a restart.

## Why an inbox

Delivery is **at least once**: if the handler succeeds but the application stops before marking the message, the message is delivered a second time. A handler must therefore tolerate duplicates.

[`IdempotentIntegrationEventHandler<TEvent, TContext>`](../../src/Lab.Shared/Events/IdempotentIntegrationEventHandler.cs) takes care of it:

1. If `inbox_messages` already contains (message id, handler name), it does nothing.
2. Otherwise it calls `HandleCoreAsync`, adds the inbox row, then calls `SaveChangesAsync` once: the effect and its record are atomic.

```csharp
internal sealed class OrderPlacedHandler(CatalogDbContext db, TimeProvider clock)
    : IdempotentIntegrationEventHandler<OrderPlacedIntegrationEvent, CatalogDbContext>(db, clock)
{
    protected override async Task HandleCoreAsync(
        OrderPlacedIntegrationEvent integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken)
    {
        var item = await Db.Items.SingleOrDefaultAsync(item => item.Id == integrationEvent.ItemId, cancellationToken);
        item?.RecordOrder(integrationEvent.Quantity);   // no SaveChangesAsync: the base class does it
    }
}
```

## Eventual consistency

The effect of an event arrives **after** the HTTP response, usually within a second. Right after `POST /orders`, `GET /catalog/items/{id}` may still show the old quantity. This is **eventual consistency**: fine for a counter, a notification or a projection, not for a rule that must block the request. In that case, use a synchronous call through the contract.

## Failures and retries

| Situation | Behavior |
| --- | --- |
| A handler throws | `Attempts` + 1, the error is kept in `Error`, the message is retried on the next pass |
| `Attempts` reaches `Outbox:MaxAttempts` (5) | The message is no longer retried. It stays in the outbox with its error, and an `Error` log is written |
| No module listens to the event | The message is marked as delivered without calling anything |
| The database is unavailable | The pass is logged and retried; the API keeps working |
| Several API instances | `FOR UPDATE SKIP LOCKED`: each message is handled by only one instance at a time |

To inspect abandoned messages:

```sql
SELECT "Id", "Type", "Attempts", "Error", "OccurredAt"
FROM orders.outbox_messages
WHERE "ProcessedAt" IS NULL AND "Attempts" >= 5;
```

Once fixed, reset `"Attempts"` to 0 to have a message delivered again. Also purge delivered messages regularly (`"ProcessedAt" < now() - interval '7 days'`) from the `outbox_messages` and `inbox_messages` tables.

## Settings

| Key | Default | Purpose |
| --- | --- | --- |
| `Outbox:Enabled` | `true` | `false` stops delivery (events stay in the outbox) |
| `Outbox:PollingIntervalMilliseconds` | `1000` | Interval between two outbox reads |
| `Outbox:BatchSize` | `20` | Messages read per pass; a full batch is followed by another without waiting |
| `Outbox:MaxAttempts` | `5` | Attempts before giving up |

The values are validated at startup.

## Adding an event

1. **Define the event** in the Contracts project of the publishing module, as an immutable record named `<Fact>IntegrationEvent`:

   ```csharp
   namespace Lab.Modules.Catalog.Contracts;

   public sealed record ItemRenamedIntegrationEvent(Guid ItemId, string Title);
   ```

   It is a contract: add properties, never remove or rename one. Messages already written must stay readable.

2. **Publish** from the handler, before `SaveChangesAsync`:

   ```csharp
   db.AddIntegrationEvent(new ItemRenamedIntegrationEvent(item.Id, item.Title), clock.GetUtcNow());
   await db.SaveChangesAsync(cancellationToken);
   ```

3. **Subscribe** from another module: reference the publishing module's Contracts project, then add a handler in `IntegrationEvents/` that derives from `IdempotentIntegrationEventHandler<TEvent, TContext>`. It is discovered by `AddModuleComponents`: nothing to wire up.

4. **Test** with an integration test that waits for the effect (`Eventually.GetAsync`), like [`OrderPlacedEventTests`](../../tests/Lab.IntegrationTests/Events/OrderPlacedEventTests.cs).

The architecture tests check that a module subscribes only to events defined in Contracts projects, and that those events are immutable.

## Going further

The outbox delivers events **in process**. If a module becomes a separate service, keep the outbox and replace in-memory delivery with sending to a broker (RabbitMQ, Azure Service Bus, Kafka): the publishing code does not change.
