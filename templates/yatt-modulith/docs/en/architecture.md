# Architecture

[Français](../architecture.md) | **English**

The solution is a **modular monolith**: one application and one deployment, split into independent modules that communicate only through public contracts and each own their data. The decisions are described in [ADR-0001](../adr/0001-modular-monolith-with-contracts.md).

## Overview

```mermaid
flowchart TB
    Host["Lab.Api (host)<br/>Program.cs, ProblemDetails, OpenAPI, health"]
    subgraph Catalog["Catalog module"]
        CatalogImpl["Lab.Modules.Catalog<br/>slices, Domain, CatalogDbContext (catalog schema)"]
        CatalogContracts["Lab.Modules.Catalog.Contracts<br/>ICatalogApi, CatalogItem"]
    end
    subgraph Orders["Orders module"]
        OrdersImpl["Lab.Modules.Orders<br/>slices, Domain, OrdersDbContext (orders schema)"]
    end
    Shared["Lab.Shared<br/>ISender, behaviors, IEndpoint, exceptions, module database"]
    Host --> CatalogImpl
    Host --> OrdersImpl
    CatalogImpl -->|implements| CatalogContracts
    OrdersImpl -->|uses| CatalogContracts
    CatalogImpl --> Shared
    OrdersImpl --> Shared
    Host --> Shared
```

| Project | Purpose | May reference |
| --- | --- | --- |
| `Lab.Api` | Host: composes the modules, owns shared HTTP concerns | `Lab.Shared`, the modules |
| `Lab.Shared` | Shared kernel: mediator, behaviors, endpoints, exceptions, module database registration | No project of the solution |
| `Lab.Modules.<Name>` | A module: its use cases, domain and data | `Lab.Shared`, its Contracts, other modules' Contracts |
| `Lab.Modules.<Name>.Contracts` | What the module offers to other modules: interfaces and DTOs | Nothing |

## A module

```
src/Modules/Catalog/
├── Lab.Modules.Catalog/
│   ├── CatalogModule.cs            The only public type: AddCatalogModule() and the "catalog" schema
│   ├── Features/                   One slice per use case
│   │   ├── CreateItem/CreateItem.cs    POST /catalog/items
│   │   └── GetItem/GetItem.cs          GET /catalog/items/{id}
│   ├── Domain/Item.cs              Entities and business rules
│   ├── Persistence/                CatalogDbContext, EF Core configurations
│   └── PublicApi/CatalogApi.cs     ICatalogApi implementation
└── Lab.Modules.Catalog.Contracts/
    ├── ICatalogApi.cs
    └── CatalogItem.cs
```

Everything is `internal` except the `<Name>Module` class. Tests reach internal types through `InternalsVisibleTo`.

Inside a module, each use case is a **vertical slice**: `Features/<UseCase>/<UseCase>.cs` holds `<UseCase>Endpoint`, `<UseCase>Command` or `<UseCase>Query`, `<UseCase>Validator`, `<UseCase>Handler` and `<UseCase>Response`. The handler uses the module's `DbContext` directly. `AddModuleComponents()` discovers the module's handlers, validators and endpoints: adding a slice changes no other file.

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
- A command that changes two modules is not atomic. When a use case needs consistency across modules, add integration events with an outbox rather than a shared transaction.

## Data

One PostgreSQL database, but **one schema per module** (`catalog`, `orders`) with its own `DbContext` and its own migrations history table. No foreign keys across schemas. See [Persistence](persistence.md).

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
| Inside a module, a slice depends on no other slice | `ModuleSliceTests` |
| Every type under `Features/` lives in a `Features/<UseCase>/` folder | `ModuleSliceTests` |
| A slice exposes one endpoint, `<UseCase>Endpoint`; the message is named `<UseCase>Command` or `<UseCase>Query` and has exactly one handler next to it | `ModuleSliceTests` |
| The validator lives in the slice of its message; endpoints go through `ISender` | `ModuleSliceTests` |

Modules are discovered from the host's references: a new module is checked without changing the tests.
