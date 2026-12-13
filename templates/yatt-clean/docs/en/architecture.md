# Architecture

[Français](../architecture.md) | **English**

The solution follows Clean Architecture: business rules sit at the center and every dependency points inward. Use cases are organized as vertical slices inside the Application layer.

## Layers

| Project | Responsibility | Depends on | Packages |
| --- | --- | --- | --- |
| `Lab.Domain` | Entities and their invariants, persistence ports (`IUnitOfWork`, `I<Entity>Repository`), domain exceptions | Nothing | None |
| `Lab.Application` | Use cases (commands and queries), mediator, pipeline behaviors, validators, response DTOs | Domain | FluentValidation, Mapster, `Microsoft.Extensions.*.Abstractions` |
| `Lab.Infrastructure` | EF Core `DbContext`, entity configurations, repository and Unit of Work implementations, health check | Application, Domain | EF Core, Npgsql |
| `Lab.Identity` | ASP.NET Core Identity accounts, `AppIdentityDbContext` (`identity` schema) and its migrations, JWT issuing; implements `IIdentityService` and `ITokenService` | Application | ASP.NET Core Identity EF Core, Npgsql, `Microsoft.IdentityModel.JsonWebTokens` |
| `Lab.Api` | Composition root, Minimal API endpoints, exception handlers, JWT validation, `ICurrentUser`, OpenAPI, container image | Application, Infrastructure, Identity | `Microsoft.AspNetCore.OpenApi`, JwtBearer, EF Core Design |

```mermaid
flowchart LR
    Api["Lab.Api"] --> Application
    Api --> Infrastructure
    Api --> Identity
    Identity["Lab.Identity"] --> Application
    Infrastructure["Lab.Infrastructure"] --> Application
    Application["Lab.Application"] --> Domain
    Infrastructure -.->|"implements IUnitOfWork, IItemRepository"| Domain
    Domain["Lab.Domain"]
```

### Dependency rules

These rules are enforced by [`LayerDependencyTests`](../../tests/Lab.ArchitectureTests/Layers/LayerDependencyTests.cs) and fail the build when broken:

- **Domain** references no other layer and no framework: not EF Core, ASP.NET Core, Mapster or FluentValidation.
- **Application** references neither Infrastructure nor Api, and neither EF Core nor ASP.NET Core.
- **Application** does not reference Identity or ASP.NET Core Identity either: it only sees its `IIdentityService`, `ITokenService` and `ICurrentUser` ports.
- **Infrastructure** references neither Identity nor Api.
- **Identity** references neither Infrastructure, Api nor Domain. See [Authentication](authentication.md).

Ports are declared in the Domain and implemented in Infrastructure (dependency inversion). The Application layer never sees EF Core types.

## Component view

```mermaid
flowchart TB
    client(["HTTP client"])

    subgraph api["Lab.Api"]
        endpoints["ItemEndpoints<br/>POST /items, GET /items/{id}"]
        errors["Exception handlers<br/>exception → ProblemDetails"]
    end

    subgraph application["Lab.Application"]
        sender["Sender (ISender)"]
        logging["LoggingBehavior"]
        validation["ValidationBehavior"]
        handlers["Feature handlers<br/>CreateItem, GetItem"]
        sender --> logging --> validation --> handlers
    end

    subgraph domain["Lab.Domain"]
        exceptions["DomainException, NotFoundException,<br/>ConflictException"]
        item["Item<br/>entity and invariants"]
        ports["IUnitOfWork, IItemRepository"]
    end

    subgraph infrastructure["Lab.Infrastructure"]
        uow["UnitOfWork + ItemRepository"]
        dbcontext["AppDbContext (EF Core)"]
    end

    database[("PostgreSQL")]

    client -->|"JSON request"| endpoints
    endpoints -->|"SendAsync(message)"| sender
    handlers -.->|"throws"| exceptions
    handlers --> item
    handlers --> ports
    uow -.->|"implements"| ports
    uow --> dbcontext --> database
    exceptions -.->|"propagates to"| errors
    errors -->|"400 / 404 / 409 / 500"| client
```

## Request flow

### Command: `POST /items`

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant E as ItemEndpoints
    participant L as LoggingBehavior
    participant V as ValidationBehavior
    participant H as CreateItemCommandHandler
    participant U as UnitOfWork
    participant P as PostgreSQL
    participant X as Exception handlers

    C->>E: POST /items { "title": "..." }
    E->>L: sender.SendAsync(CreateItemCommand)
    L->>V: next()
    V->>V: CreateItemCommandValidator
    alt invalid shape
        V--)L: ValidationException
        L--)X: logged as warning, rethrown
        X-->>C: 400 ValidationProblemDetails (errors per field)
    else valid
        V->>H: next()
        H->>H: Item.Create(title, now) enforces invariants
        H->>U: Items.ExistsWithTitleAsync(title)
        U->>P: SELECT
        alt title already used
            H--)L: ConflictException
            L--)X: logged as warning, rethrown
            X-->>C: 409 ProblemDetails
        else title available
            H->>U: Items.Add(item), SaveChangesAsync()
            U->>P: INSERT (single transaction)
            H-->>L: CreateItemResponse
            L-->>E: CreateItemResponse
            E-->>C: 201 Created, Location: /items/{id}
        end
    end
    Note over X: Any other exception is a fault:<br/>500 ProblemDetails with traceId, no technical details.
```

### Query: `GET /items/{id}`

`GetItemQuery` has no validator, so `ValidationBehavior` passes straight through, and nothing is saved.

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant E as ItemEndpoints
    participant L as LoggingBehavior
    participant V as ValidationBehavior
    participant H as GetItemQueryHandler
    participant U as UnitOfWork
    participant P as PostgreSQL
    participant X as Exception handlers

    C->>E: GET /items/{id}
    E->>L: sender.SendAsync(GetItemQuery)
    L->>V: next()
    V->>H: next() (no validator)
    H->>U: Items.GetByIdAsync(id)
    U->>P: SELECT (no tracking)
    alt not found
        H--)L: NotFoundException
        L--)X: logged as warning, rethrown
        X-->>C: 404 ProblemDetails
    else found
        H-->>L: GetItemResponse
        L-->>E: GetItemResponse
        E-->>C: 200 OK
    end
```

## Folder conventions

Two rules apply everywhere:

1. **One type per file**, and the namespace matches the folder.
2. **A folder contains types of a single role.** The folder name states the role.

The Application layer is organized **by feature, then by use case**. Everything needed to understand or change a use case is in one folder.

```
src/Lab.Domain/
├── Abstractions/            IUnitOfWork                          ports shared by all features
├── Exceptions/              DomainException, NotFoundException, ConflictException
└── Items/
    ├── Entities/            Item
    └── Repositories/        IItemRepository

src/Lab.Application/
├── DependencyInjection.cs                                        AddApplication(); the only root file
├── Messaging/
│   ├── Interfaces/          IRequest, IRequestHandler, IPipelineBehavior, ISender
│   └── Senders/             Sender
├── Behaviors/               LoggingBehavior, ValidationBehavior
└── Features/
    └── Items/
        ├── Commands/
        │   └── CreateItem/  CreateItemCommand, CreateItemCommandHandler,
        │                    CreateItemCommandValidator, CreateItemResponse
        └── Queries/
            └── GetItem/     GetItemQuery, GetItemQueryHandler, GetItemResponse

src/Lab.Infrastructure/
├── DependencyInjection.cs                                        AddInfrastructure(configuration)
└── Persistence/
    ├── Contexts/            AppDbContext
    ├── Configurations/      ItemConfiguration
    ├── Repositories/        ItemRepository
    ├── UnitsOfWork/         UnitOfWork
    └── Initializers/        DatabaseInitializer

src/Lab.Api/
├── Program.cs                                                    composition root
├── Endpoints/               ItemEndpoints
└── ExceptionHandlers/       Validation, Domain, NotFound, Conflict, Unhandled
```

### Enforced conventions

[`FolderConventionTests`](../../tests/Lab.ArchitectureTests/Conventions/FolderConventionTests.cs) checks the following:

| Rule | Example |
| --- | --- |
| Types ending in a role suffix live in that role's folder | `*Repository` in `Repositories/`, `*DbContext` in `Contexts/`, `*ExceptionHandler` in `ExceptionHandlers/`, `*UnitOfWork` in `UnitsOfWork/` |
| Application interfaces live in an `Interfaces/` folder | `ISender` in `Messaging/Interfaces/` |
| Domain interfaces live in `<Feature>/Repositories/` or `Abstractions/` | `IItemRepository`, `IUnitOfWork` |
| Commands live in `Features/<Feature>/Commands/<UseCase>/`, queries in `Features/<Feature>/Queries/<UseCase>/` | `CreateItemCommand` in `Commands/CreateItem/` |
| The use-case folder is named after the message | `GetItemQuery` must be in `Queries/GetItem/` |
| Handlers, validators, requests and responses sit next to their message | `CreateItemCommandHandler` in `Commands/CreateItem/` |
| Pipeline behaviors live in `Behaviors/` | `LoggingBehavior<,>` |

When you introduce a new role (for example `Specifications/`), create its folder and add a rule to this test class.

Other architectural rules are covered by [`MessagingConventionTests`](../../tests/Lab.ArchitectureTests/Conventions/MessagingConventionTests.cs) and [`UnitOfWorkConventionTests`](../../tests/Lab.ArchitectureTests/Conventions/UnitOfWorkConventionTests.cs). See [Testing](testing.md#architecture-tests).

## Design notes

- **Entities protect their invariants.** State changes only through methods that validate input (`Item.Create`, `Item.Rename`) and throw `DomainException` on violation. EF Core uses a private parameterless constructor.
- **Identifiers are generated in the domain** with `Guid.CreateVersion7`, so they are known before saving and sort by creation time. The EF configuration sets `ValueGeneratedNever()`.
- **Time is injected** through `TimeProvider`, registered as `TimeProvider.System` and replaced by a fixed clock in tests.
- **Domain entities never leave the Application layer.** Each use case returns its own response record, even when two responses have the same shape, so slices evolve independently.
- **Endpoints describe the success path only.** Failures are exceptions handled centrally; see [Error handling](error-handling.md).

Design decisions and their trade-offs are recorded in [`docs/adr`](../adr/README.md).
