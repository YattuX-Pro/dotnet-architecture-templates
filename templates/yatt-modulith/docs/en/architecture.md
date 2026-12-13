# Architecture

[Français](../architecture.md) | **English**

The solution is a **modular monolith**: one application and one deployment, split into independent modules that communicate only through public contracts and each own their data. The decisions are described in [ADR-0001](../adr/0001-modular-monolith-with-contracts.md).

## Overview

```mermaid
flowchart TB
    Host["Lab.Api (host)<br/>Program.cs, ProblemDetails, OpenAPI, health,<br/>JWT, rate limiting, OpenTelemetry"]
    subgraph Catalog["Catalog module"]
        CatalogImpl["Lab.Modules.Catalog<br/>slices, Domain, CatalogDbContext (catalog schema)"]
        CatalogContracts["Lab.Modules.Catalog.Contracts<br/>ICatalogApi, CatalogItem"]
    end
    subgraph Orders["Orders module"]
        OrdersImpl["Lab.Modules.Orders<br/>slices, Domain, OrdersDbContext (orders schema)"]
        OrdersContracts["Lab.Modules.Orders.Contracts<br/>OrderPlacedIntegrationEvent"]
    end
    Shared["Lab.Shared<br/>ISender, behaviors, IEndpoint, exceptions, module database,<br/>persistence, outbox and inbox, paging, permissions"]
    Host --> CatalogImpl
    Host --> OrdersImpl
    CatalogImpl -->|implements| CatalogContracts
    OrdersImpl -->|uses| CatalogContracts
    OrdersImpl -->|publishes| OrdersContracts
    CatalogImpl -->|subscribes| OrdersContracts
    CatalogImpl --> Shared
    OrdersImpl --> Shared
    Host --> Shared
```

| Project | Purpose | May reference |
| --- | --- | --- |
| `Lab.Api` | Host: composes the modules, owns shared HTTP concerns (errors, authentication, rate limiting, CORS, telemetry, probes) | `Lab.Shared`, the modules |
| `Lab.Shared` | Shared kernel: mediator, behaviors, endpoints, exceptions, module database and its migrations, outbox and inbox, paging, permissions (`ICurrentUser`, `AddPermissionPolicies`) | No project of the solution |
| `Lab.Modules.<Name>` | A module: its use cases, domain and data | `Lab.Shared`, its Contracts, other modules' Contracts |
| `Lab.Modules.<Name>.Contracts` | What the module offers to other modules: interfaces, DTOs and integration events | Nothing |

## A module

```
src/Modules/Catalog/
├── Lab.Modules.Catalog/
│   ├── CatalogModule.cs            The only public type: AddCatalogModule(), the "catalog" schema, the write policy
│   ├── CatalogPermissions.cs       Module permissions (catalog:write)
│   ├── Features/                   One slice per use case
│   │   ├── CreateItem/                 POST /catalog/items (catalog:write permission)
│   │   │   ├── CreateItemCommand.cs
│   │   │   ├── CreateItemResponse.cs
│   │   │   ├── CreateItemValidator.cs
│   │   │   ├── CreateItemHandler.cs
│   │   │   └── CreateItemEndpoint.cs
│   │   ├── GetItem/                    GET /catalog/items/{id}
│   │   │   └── GetItemQuery.cs, GetItemResponse.cs, GetItemHandler.cs, GetItemEndpoint.cs
│   │   └── ListItems/                  GET /catalog/items?page=1&pageSize=20
│   │       └── ListItemsQuery.cs, ItemSummary.cs, ListItemsValidator.cs, ListItemsHandler.cs, ListItemsEndpoint.cs
│   ├── Domain/Item.cs              Entities and business rules
│   ├── IntegrationEvents/          Reactions to other modules' events (OrderPlacedHandler)
│   ├── Persistence/                CatalogDbContext, EF Core configurations, Migrations/
│   └── PublicApi/CatalogApi.cs     ICatalogApi implementation
└── Lab.Modules.Catalog.Contracts/
    ├── ICatalogApi.cs
    └── CatalogItem.cs
```

Everything is `internal` except the `<Name>Module` class. Tests reach internal types through `InternalsVisibleTo`.

Inside a module, each use case is a **vertical slice**: the `Features/<UseCase>/` folder follows the CQRS pattern, with one type per file named after the type (`<UseCase>Command.cs` or `<UseCase>Query.cs`, `<UseCase>Response.cs` and any other DTO, `<UseCase>Validator.cs`, `<UseCase>Handler.cs`, `<UseCase>Endpoint.cs`). These files share the slice namespace ([ADR-0005](../adr/0005-one-type-per-file-in-slices.md)). The handler uses the module's `DbContext` directly. `AddModuleComponents()` discovers the module's handlers, validators and endpoints: adding a slice changes no other file.

## Communication between modules

A module never uses another module's internal types or tables. It goes through that module's **Contracts** project:

```mermaid
sequenceDiagram
    participant C as Client
    participant E as PlaceOrderEndpoint
    participant H as PlaceOrderHandler (Orders)
    participant A as ICatalogApi (Catalog.Contracts)
    participant D as OrdersDbContext
    C->>E: POST /orders
    E->>H: through ISender and the pipeline
    H->>A: GetItemAsync(itemId)
    A-->>H: CatalogItem or null
    H->>D: Add(Order) + SaveChangesAsync
    E-->>C: 201 Created
```

- The call is synchronous and in-process: a plain interface method resolved by dependency injection.
- The contract returns DTOs only (`CatalogItem`), never an entity.
- The consuming module keeps a copy of the data it needs (`Order.ItemTitle`): it does not read the catalog again to display an order.
- A `SaveChangesAsync` covers one module only: there is no transaction shared between modules.

To **notify** other modules of a fact without calling them, a module publishes an **integration event** defined in its Contracts project. The event is written to the module's outbox in the same transaction as the change, then delivered in the background to the subscribing modules, which handle it once thanks to their inbox. In the sample, `Orders` publishes `OrderPlacedIntegrationEvent` and `Catalog` increases the item's ordered quantity. See [Integration events](integration-events.md) and [ADR-0004](../adr/0004-integration-events-with-outbox.md).

| Need | Mechanism |
| --- | --- |
| Another module's answer decides the request | Synchronous call through a contract interface |
| Another module must react, later, to a fact | Integration event (eventual consistency) |

## Security

The host configures JWT authentication, rate limiting and CORS once. Each module declares its own **permissions** (`catalog:write`, `orders:write`) in its `Add<Name>Module()` method and requires them on its write endpoints: a token that grants rights on one module grants none on another. See [Security](security.md).

## Data

One PostgreSQL database, but **one schema per module** (`catalog`, `orders`) with its own `DbContext`, its own migrations, its own migrations history table and its `outbox_messages` and `inbox_messages` tables. No foreign keys across schemas. See [Persistence](persistence.md).

## Mediator and pipeline

The mediator (`ISender`) and its behaviors live in `Lab.Shared` and are shared by every module. `AddMessaging()` registers the sender and the pipeline in this order:

1. `LoggingBehavior`: logs the start, end, duration and any error of each message.
2. `ValidationBehavior`: runs the message's validators and throws a `ValidationException` with all errors; the handler is not called.

A behavior added in `Lab.Shared/Behaviors` and registered in `AddMessaging()` applies to every module.

## Enforced rules

The architecture tests fail the build when a rule is broken:

| Rule | Test |
| --- | --- |
| A module references only other modules' Contracts | `ModuleBoundaryTests` |
| Contracts depend on no project of the solution | `ModuleBoundaryTests` |
| `Lab.Shared` depends on no module | `ModuleBoundaryTests` |
| A module exposes only its `<Name>Module` class | `ModuleBoundaryTests` |
| A module's domain depends on neither EF Core, ASP.NET Core nor FluentValidation | `ModuleBoundaryTests` |
| Each module has exactly one `DbContext`, in its own schema, and no two modules share a schema | `ModuleBoundaryTests` |
| Each module has its outbox and inbox; its migrations live in `Persistence/Migrations` | `ModuleBoundaryTests` |
| A module subscribes only to events defined in Contracts projects; those events are immutable records | `ModuleBoundaryTests` |
| No write endpoint without authorization | `EndpointSecurityConventionTests` (integration) |
| Inside a module, a slice depends on no other slice | `ModuleSliceTests` |
| Every type under `Features/` lives in a `Features/<UseCase>/` folder | `ModuleSliceTests` |
| One type per file, named after the type, slices included (`src/` and `tests/`, migrations excepted) | `OneTypePerFileTests` |
| Only `Lab.Api/Security` knows tokens and claims; modules know neither claims, nor authentication, nor `HttpContext` | `SecurityConventionTests` |
| A slice exposes one endpoint, `<UseCase>Endpoint`; the message is named `<UseCase>Command` or `<UseCase>Query` and has exactly one handler next to it | `ModuleSliceTests` |
| The validator lives in the slice of its message; endpoints go through `ISender` | `ModuleSliceTests` |

Modules are discovered from the host's references: a new module is checked without changing the tests.
