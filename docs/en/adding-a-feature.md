# Adding a feature

[Français](../adding-a-feature.md) | **English**

This guide walks through two common changes:

- [adding a use case to an existing feature](#add-a-use-case) (a `RenameItem` command exposed as `PUT /items/{id}`);
- [adding a new feature with its own aggregate](#add-a-feature-with-a-new-aggregate) (`Projects`).

Throughout, `Lab` stands for your solution name.

## Conventions at a glance

| Element | Location | Naming |
| --- | --- | --- |
| Command | `Application/Features/<Feature>/Commands/<UseCase>/` | `<UseCase>Command : IRequest<<UseCase>Response>` |
| Query | `Application/Features/<Feature>/Queries/<UseCase>/` | `<UseCase>Query : IRequest<<UseCase>Response>` |
| Handler | Same folder as its message | `<UseCase>CommandHandler`, `<UseCase>QueryHandler` |
| Validator (optional) | Same folder as its message | `<UseCase>CommandValidator : AbstractValidator<<UseCase>Command>` |
| Response | Same folder as its message | `<UseCase>Response`, property names matching the entity |
| HTTP body, when it differs from the message | Same folder as its message | `<UseCase>Request` |
| Entity | `Domain/<Feature>/Entities/` | Singular noun |
| Repository port | `Domain/<Feature>/Repositories/` | `I<Entity>Repository` |
| Repository implementation | `Infrastructure/Persistence/Repositories/` | `<Entity>Repository` |
| EF configuration | `Infrastructure/Persistence/Configurations/` | `<Entity>Configuration` |
| Endpoints | `Api/Endpoints/` | `<Entity>Endpoints` with a `Map<Entity>Endpoints` extension |

All of these are verified by the architecture tests. A misplaced or misnamed type fails `dotnet test`.

**Nothing needs to be registered by hand** in the Application layer: handlers and validators are discovered by assembly scanning, and the pipeline applies to every message. **Mapster needs no configuration**: name response properties after the entity's properties.

## Add a use case

### 1. Extend the domain if needed

Business rules belong to the entity. `Item.Rename` already validates the title, so nothing changes in the entity here.

The handler needs to load a **tracked** entity to modify it (`GetByIdAsync` uses `AsNoTracking` for reads). Add a method to the port and its implementation:

```csharp
// Domain/Items/Repositories/IItemRepository.cs
Task<Item?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken);

// Infrastructure/Persistence/Repositories/ItemRepository.cs
public Task<Item?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
    db.Items.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
```

Implement it in the unit-test fake [`InMemoryItemRepository`](../../tests/Lab.UnitTests/Fakes/InMemoryItemRepository.cs) too.

### 2. Create the slice

```
src/Lab.Application/Features/Items/Commands/RenameItem/
├── RenameItemCommand.cs
├── RenameItemCommandHandler.cs
├── RenameItemCommandValidator.cs
├── RenameItemRequest.cs
└── RenameItemResponse.cs
```

```csharp
namespace Lab.Application.Features.Items.Commands.RenameItem;

public sealed record RenameItemCommand(Guid Id, string Title) : IRequest<RenameItemResponse>;

// HTTP body: the identifier comes from the route.
public sealed record RenameItemRequest(string Title);

public sealed record RenameItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);
```

```csharp
public sealed class RenameItemCommandValidator : AbstractValidator<RenameItemCommand>
{
    public RenameItemCommandValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty()
            .MaximumLength(Item.TitleMaxLength);
    }
}
```

```csharp
public sealed class RenameItemCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<RenameItemCommand, RenameItemResponse>
{
    public async Task<RenameItemResponse> HandleAsync(RenameItemCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await unitOfWork.Items.FindForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), request.Id);

        item.Rename(request.Title);                     // DomainException → 400
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return item.Adapt<RenameItemResponse>();
    }
}
```

Handler guidelines:

- Inject `IUnitOfWork`, never a repository (`UnitOfWorkConventionTests`).
- Call `SaveChangesAsync` once, after every rule has passed. Use `ExecuteInTransactionAsync` only when several saves must be atomic ([Persistence](persistence.md#explicit-transactions)).
- Signal expected failures with the domain exceptions (`NotFoundException`, `ConflictException`, `DomainException`); do not return `null` or status codes ([Error handling](error-handling.md)).
- Do not log entry, exit or failures; `LoggingBehavior` does it.

### 3. Map the endpoint

```csharp
// Api/Endpoints/ItemEndpoints.cs
group.MapPut("/{id:guid}", async (Guid id, RenameItemRequest body, ISender sender, CancellationToken cancellationToken) =>
{
    var item = await sender.SendAsync(new RenameItemCommand(id, body.Title), cancellationToken);
    return TypedResults.Ok(item);
});
```

Endpoints only describe the success path and only depend on `ISender`.

### 4. Test it

| Test | Project | Location |
| --- | --- | --- |
| Handler behavior with fakes (success, not found, domain rule, single save) | `Lab.UnitTests` | `Application/Features/Items/Commands/RenameItem/RenameItemCommandHandlerTests.cs` |
| Validator rules | `Lab.UnitTests` | `Application/Features/Items/Commands/RenameItem/RenameItemCommandValidatorTests.cs` |
| HTTP contract (200, 400, 404) against PostgreSQL | `Lab.IntegrationTests` | `Endpoints/ItemEndpointsTests.cs` |

Add a request to `Lab.Api.http` so the endpoint can be tried by hand. See [Testing](testing.md) for the available fakes and fixtures.

## Add a feature with a new aggregate

Example: a `Project` aggregate with a `CreateProject` command.

### Domain

```
src/Lab.Domain/Projects/
├── Entities/Project.cs
└── Repositories/IProjectRepository.cs
```

Model the entity the same way as `Item`: private setters, a private parameterless constructor for EF Core, a static factory that enforces invariants and generates the identifier with `Guid.CreateVersion7(now)`.

Expose the repository through the Unit of Work:

```csharp
// Domain/Abstractions/IUnitOfWork.cs
IProjectRepository Projects { get; }
```

### Infrastructure

```
src/Lab.Infrastructure/Persistence/
├── Configurations/ProjectConfiguration.cs     IEntityTypeConfiguration<Project>
└── Repositories/ProjectRepository.cs          internal sealed, depends on AppDbContext
```

```csharp
// Persistence/Contexts/AppDbContext.cs
public DbSet<Project> Projects => Set<Project>();

// Persistence/UnitsOfWork/UnitOfWork.cs
private ProjectRepository? _projects;
public IProjectRepository Projects => _projects ??= new ProjectRepository(db);
```

Configurations are picked up by `ApplyConfigurationsFromAssembly`. Repositories are not registered in DI; the Unit of Work creates them so they share its `DbContext`. Add a migration once the model is ready ([Persistence › Migrations](persistence.md#migrations)).

### Application and Api

```
src/Lab.Application/Features/Projects/
├── Commands/CreateProject/      CreateProjectCommand, ...Handler, ...Validator, CreateProjectResponse
└── Queries/GetProject/          GetProjectQuery, ...Handler, GetProjectResponse

src/Lab.Api/Endpoints/ProjectEndpoints.cs
```

```csharp
// Program.cs
app.MapProjectEndpoints();
```

### Tests

- Add a `FakeUnitOfWork.Projects` property and an in-memory repository in `tests/Lab.UnitTests/Fakes/` so handler tests stay database-free.
- `MappingConventionTests` automatically pairs every `Features/Projects/**/…Response` with the entities in `Domain/Projects/Entities` and fails if a response property has no source.
- `UnitOfWorkConventionTests.Chaque_depot_est_expose_par_le_unit_of_work` fails if `IProjectRepository` is not exposed by `IUnitOfWork`.

## When a response does not match the entity

`MappingConventionTests` requires every property of a `…Response` to have a same-named source on the feature's entity, because Mapster would otherwise leave it empty without any error. When a response needs a value the entity does not carry under that name (a computed count, a flattened child):

- prefer exposing it on the entity as a read-only property (`public int MemberCount => _members.Count;`), which keeps `Adapt<T>()` working; or
- build the response explicitly in the handler (`new GetProjectResponse(project.Id, project.Name, project.Members.Count)`) and exclude that response from the convention test.

Avoid global Mapster configuration: it moves slice-specific logic away from the slice.
