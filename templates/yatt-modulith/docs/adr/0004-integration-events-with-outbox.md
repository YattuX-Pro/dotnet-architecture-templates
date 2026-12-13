# ADR-0004: Communicate asynchronously between modules with integration events, an outbox and an inbox

- **Status:** Accepted
- **Date:** 2026-12-13

## Context

[ADR-0001](0001-modular-monolith-with-contracts.md) lets modules call each other synchronously through contract interfaces. Some needs do not fit that model: a module must react to a fact in another module (an order was placed, so the catalog updates its ordered quantity) without the publisher knowing its subscribers, and without a failure in the subscriber failing the publisher's request.

A `SaveChangesAsync` covers one module's `DbContext`. Writing the change and notifying other modules are two separate operations, and the process can stop between them.

## Options considered

1. **In-memory publication after `SaveChangesAsync`** (an in-process event bus). Simple, but an event is lost if the process stops after the commit, and a subscriber failure either surfaces in the publisher's request or disappears silently.
2. **One transaction across modules** (a shared `DbContext` or a distributed transaction). Breaks schema ownership and couples modules at the database level.
3. **Transactional outbox and idempotent inbox, delivered in process**: the event is a row written in the same transaction as the change; a background processor per module delivers pending rows to the subscribers; each subscriber records the message id in its own inbox in the same transaction as its effect.
4. **A message broker** (RabbitMQ, Azure Service Bus, Kafka). Needed once modules run in separate processes; extra infrastructure to run locally and in production for a single deployable unit. It still needs an outbox to publish reliably.

## Decision

Option 3:

- Events are immutable records named `<Fact>IntegrationEvent`, defined in the publisher's Contracts project. Subscribers reference only Contracts projects (enforced by architecture tests).
- Each module has its own `outbox_messages` and `inbox_messages` tables in its schema.
- `OutboxProcessor<TContext>` polls with `FOR UPDATE SKIP LOCKED`, so several instances can run without delivering the same message concurrently. Delivery runs inside the EF execution strategy.
- Delivery is at least once. `IdempotentIntegrationEventHandler<TEvent, TContext>` skips messages already in the inbox and saves the effect and the inbox row together.
- Failed deliveries are retried up to `Outbox:MaxAttempts`, then left in the outbox with their error for an operator.

## Consequences

- No lost events and no events for changes that were rolled back.
- Subscribers see changes with a delay (eventual consistency, usually under a second). Rules that must block a request keep using synchronous contract calls.
- Handlers must be idempotent; the base class covers the common case.
- Polling adds a small constant load on the database; the interval and batch size are configurable, and a partial index keeps the pending-message query cheap.
- Outbox and inbox tables grow and need a periodic purge of processed rows.
- Moving a module to its own service later means replacing in-process delivery with a broker publisher; the publishing code and the outbox stay the same.
