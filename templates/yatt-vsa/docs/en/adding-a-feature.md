# Adding a feature

[Français](../adding-a-feature.md) | **English**

A use case is a slice: one folder, with one file per type inside (command or query, DTOs, validator, handler, endpoint). This page shows a command on an existing feature, then a new feature with its entity.

## New slice: rename an item

### 1. Create the slice files

Folder `src/Lab.Api/Features/Items/RenameItem/`, one file per type (CQRS pattern). All files share the slice namespace.

`RenameItemCommand.cs`, the command: what the caller asks for:

```csharp
using Lab.Api.Common.Messaging;

namespace Lab.Api.Features.Items.RenameItem;

public sealed record RenameItemCommand(Guid Id, string Title) : IRequest<RenameItemResponse>;
```

`RenameItemBody.cs`, the JSON body of the HTTP request (the id comes from the route):

```csharp
namespace Lab.Api.Features.Items.RenameItem;

public sealed record RenameItemBody(string Title);
```

`RenameItemResponse.cs`, the DTO returned by the API:

```csharp
namespace Lab.Api.Features.Items.RenameItem;

public sealed record RenameItemResponse(Guid Id, string Title);
```

`RenameItemValidator.cs`, the shape rules:

```csharp
using FluentValidation;
using Lab.Api.Domain.Items;

namespace Lab.Api.Features.Items.RenameItem;

public sealed class RenameItemValidator : AbstractValidator<RenameItemCommand>
{
    public RenameItemValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty().WithMessage("Le titre est obligatoire.")
            .MaximumLength(Item.TitleMaxLength).WithMessage($"Le titre ne doit pas dépasser {Item.TitleMaxLength} caractères.");
    }
}
```

`RenameItemHandler.cs`, the use case:

```csharp
using Lab.Api.Common.Exceptions;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Persistence;
using Lab.Api.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Features.Items.RenameItem;

public sealed class RenameItemHandler(AppDbContext db) : IRequestHandler<RenameItemCommand, RenameItemResponse>
{
    public async Task<RenameItemResponse> HandleAsync(RenameItemCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await db.Items.SingleOrDefaultAsync(item => item.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), request.Id);

        item.Rename(request.Title);   // the business rule stays in the entity
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            throw new ConflictException($"Un élément porte déjà le titre « {item.Title} ».");
        }

        return new RenameItemResponse(item.Id, item.Title);
    }
}
```

`RenameItemEndpoint.cs`, the HTTP route, which only talks to `ISender`:

```csharp
using Lab.Api.Common.Endpoints;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Security;

namespace Lab.Api.Features.Items.RenameItem;

public sealed class RenameItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("/items/{id:guid}/title", async (Guid id, RenameItemBody body, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.SendAsync(new RenameItemCommand(id, body.Title), cancellationToken)))
            .WithName("RenameItem")
            .WithTags("Items")
            .RequireAuthorization(AuthorizationPolicies.ItemsWrite)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
}
```
`RequireAuthorization` is mandatory on a slice that writes: without it, `EndpointSecurityConventionTests` fails. `Produces...` describes the error responses in the OpenAPI document.

Nothing else to wire: the endpoint, handler and validator are discovered at startup, and the pipeline (logging, validation) applies.

### 2. Test it

| What | Where | Test type |
| --- | --- | --- |
| The validator | `tests/Lab.UnitTests/Features/Items/RenameItem/RenameItemValidatorTests.cs` | Unit |
| A new entity rule | `tests/Lab.UnitTests/Domain/Items/ItemTests.cs` | Unit |
| The handler and endpoint (200, 400, 401, 404, 409) | `tests/Lab.IntegrationTests/Features/Items/ItemEndpointsTests.cs`, with `factory.CreateWriterClient()` | Integration (PostgreSQL) |

Also add a request to `src/Lab.Api/Lab.Api.http`.

## New feature: projects

1. **Entity**: `src/Lab.Api/Domain/Projects/Project.cs`. A private constructor for EF Core, a `Create` factory method, and state changed only through methods that check the rules and throw `DomainException`. Use `Item` as the model.
2. **EF Core configuration**: `src/Lab.Api/Common/Persistence/Configurations/ProjectConfiguration.cs`, implementing `IEntityTypeConfiguration<Project>` (table, key, lengths, indexes). It is applied automatically.
3. **DbSet**: add `public DbSet<Project> Projects => Set<Project>();` to `AppDbContext`.
4. **Migration**: `dotnet ef migrations add AddProjects --project src/Lab.Api --output-dir Common/Persistence/Migrations` (see [Persistence › Migrations](persistence.md#migrations)). Without it, `MigrationTests` fails.
5. **Permission**: add `ProjectsWrite = "projects:write"` to [`AuthorizationPolicies`](../../src/Lab.Api/Common/Security/AuthorizationPolicies.cs) and its policy in `AddSecurity` (see [Security](security.md#authorization-one-scope-per-permission)).
6. **Slices**: the `Features/Projects/CreateProject/` and `Features/Projects/GetProject/` folders, one file per type, following the model above.

## Rules

The architecture tests enforce them:

- One folder per slice, `Features/<Feature>/<UseCase>/`, and a message named `<UseCase>Command` or `<UseCase>Query`.
- One type per file, named after the type.
- Exactly one handler per message and one endpoint per slice (`<UseCase>Endpoint`), inside the slice.
- No reference to another slice. Shared code moves to `Domain/` or `Common/` (see [Architecture › Sharing code between slices](architecture.md#sharing-code-between-slices)).
- Endpoints go through `ISender`.
- An endpoint that writes (`POST`, `PUT`, `PATCH`, `DELETE`) requires authorization.
