# Architecture

[Français](../architecture.md) | **English**

The solution follows **Vertical Slice Architecture**: code is organized by use case, not by technical layer. Each use case (a *slice*) contains everything it needs, from the HTTP route to the database, in a single folder. The decisions are described in [ADR-0001](../adr/0001-vertical-slices-with-in-house-mediator.md).

## Layout

```
src/Lab.Api/
├── Features/                       Slices, grouped by feature
│   └── Items/
│       ├── CreateItem/CreateItem.cs    POST /items
│       ├── GetItem/GetItem.cs          GET /items/{id}
│       └── ListItems/ListItems.cs      GET /items?page=&pageSize=
├── Domain/                         Entities and business rules, free of EF Core and ASP.NET Core
│   └── Items/Item.cs
├── Common/                         Technical code shared by every slice
│   ├── Messaging/                  ISender, IRequest, IRequestHandler, IPipelineBehavior, Sender
│   ├── Behaviors/                  LoggingBehavior, ValidationBehavior
│   ├── Endpoints/                  IEndpoint, route discovery and mapping
│   ├── Exceptions/                 DomainException, NotFoundException, ConflictException
│   ├── ExceptionHandlers/          Exceptions mapped to ProblemDetails
│   ├── Persistence/                AppDbContext, configurations, migrations, initialization
│   ├── Pagination/                 PagedResponse<T>, paging bounds
│   ├── Security/                   JWT, authorization policies, CORS
│   ├── RateLimiting/               Rate limiting and its options
│   └── Observability/              OpenTelemetry, health probes
└── Program.cs                      Composition root
```

There is a single application project: boundaries are kept by folders and enforced by architecture tests, not by project references.

## Anatomy of a slice

A slice `Features/<Feature>/<UseCase>/<UseCase>.cs` contains, in one file:

| Type | Purpose |
| --- | --- |
| `<UseCase>Command` or `<UseCase>Query` | The message: a command changes state, a query reads. A record implementing `IRequest<<UseCase>Response>` |
| `<UseCase>Response` | What the API returns. The entity never leaves the slice |
| `<UseCase>Validator` (optional) | FluentValidation shape rules, applied by `ValidationBehavior` |
| `<UseCase>Handler` | The use case. Uses `AppDbContext` and domain entities |
| `<UseCase>Endpoint` | The HTTP route (`IEndpoint`). Only calls `ISender` |

Handlers, validators and endpoints are discovered automatically: adding a slice changes neither `Program.cs` nor any other file.

## Request flow

```mermaid
sequenceDiagram
    participant C as Client
    participant E as CreateItemEndpoint
    participant S as ISender
    participant L as LoggingBehavior
    participant V as ValidationBehavior
    participant H as CreateItemHandler
    participant D as AppDbContext
    C->>E: POST /items
    E->>S: SendAsync(CreateItemCommand)
    S->>L: HandleAsync
    L->>V: next()
    V->>H: next() when the command is valid
    H->>D: AnyAsync / Add / SaveChangesAsync
    H-->>E: CreateItemResponse
    E-->>C: 201 Created
```

An exception thrown by the validator, the entity or the handler bubbles up to the handlers in `Common/ExceptionHandlers`, which write a `ProblemDetails` response. See [Error handling](error-handling.md).

## Sharing code between slices

A slice depends on no other slice. When two slices need the same code:

| What is shared | Where it goes |
| --- | --- |
| A business rule or invariant | A method on the entity in `Domain/` |
| A reused query | An `IQueryable<T>` extension method in `Domain/<Feature>/` when it expresses a business rule, otherwise a copy in each slice |
| A cross-cutting behavior (logging, transaction, authorization) | An `IPipelineBehavior` in `Common/Behaviors` |
| A technical service (clock, email sending) | An interface and its implementation in `Common/` |

Duplicating a few lines between two slices is acceptable: it is what lets you change one slice without risk for the others.

## Mediator and pipeline

`ISender` is the same minimal mediator as in the `yatt-clean` template. `AddMessaging()` registers the sender, every handler, every validator, then the pipeline in this order:

1. `LoggingBehavior`: logs the start, end, duration and any error of each message (Warning for client errors, Error for failures).
2. `ValidationBehavior`: runs every validator of the message and throws a `ValidationException` with all errors; the handler is not called.

To add a behavior, create a class implementing `IPipelineBehavior<TRequest, TResponse>` in `Common/Behaviors` and register it in `AddMessaging()`.

## Enforced rules

The architecture tests fail the build when a rule is broken:

| Rule | Test |
| --- | --- |
| A slice depends on no other slice | `SliceIsolationTests` |
| Every type under `Features/` lives in a `Features/<Feature>/<UseCase>/` folder | `SliceIsolationTests` |
| `Common/` and `Domain/` do not depend on slices | `SliceIsolationTests` |
| `Domain/` depends on neither EF Core, ASP.NET Core, FluentValidation nor persistence | `SliceIsolationTests` |
| A slice exposes exactly one endpoint, named `<UseCase>Endpoint` | `SliceStructureTests` |
| The message is named `<UseCase>Command` or `<UseCase>Query` and has exactly one handler, in its slice | `SliceStructureTests` |
| The validator lives in the slice of its message | `SliceStructureTests` |
| Endpoints go through `ISender`, never directly to a handler | `SliceStructureTests` |
| Each technical type lives in the folder of its role under `Common/` | `FolderConventionTests` |
