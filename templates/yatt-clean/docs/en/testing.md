# Testing

[Français](../testing.md) | **English**

The solution has three test projects. All use xUnit v3 on Microsoft.Testing.Platform (configured in [`global.json`](../../global.json)) and Shouldly for assertions.

```bash
dotnet test --solution Lab.slnx                      # all suites
dotnet test --project tests/Lab.UnitTests            # one suite
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura
```

| Project | Scope | Dependencies | Docker |
| --- | --- | --- | --- |
| `Lab.UnitTests` | Domain rules, handlers, validators, behaviors, sender, mapping conventions | Fakes only | No |
| `Lab.ArchitectureTests` | Layer dependencies, folder and naming conventions, mediator and Unit of Work rules | Compiled assemblies (NetArchTest, reflection) | No |
| `Lab.IntegrationTests` | Full HTTP pipeline, error contract, EF Core Unit of Work | `WebApplicationFactory`, Testcontainers PostgreSQL | Yes, except `ErrorResponseTests` |

Test classes mirror the production folder structure (`Application/Features/Items/Commands/CreateItem/CreateItemCommandHandlerTests.cs`).

## Unit tests

Handlers are constructed directly with fakes from [`tests/Lab.UnitTests/Fakes`](../../tests/Lab.UnitTests/Fakes). No container, sender or database is involved.

| Fake | Purpose |
| --- | --- |
| `FakeUnitOfWork` | In-memory repositories; `SaveCount` records how many times the handler committed |
| `InMemoryItemRepository` | List-backed `IItemRepository`; `All` exposes stored items |
| `FixedClock` | `TimeProvider` returning a fixed instant |
| `FakeLogger`, `SharedFakeLogger`, `LogEntry` | Capture log entries and levels for behavior tests |
| `RecordingBehavior` | Records pipeline execution order in `SenderTests` |

```csharp
[Fact]
public async Task HandleAsync_enregistre_l_element_et_le_renvoie()
{
    var now = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    var unitOfWork = new FakeUnitOfWork();
    var handler = new CreateItemCommandHandler(unitOfWork, new FixedClock(now));

    var response = await handler.HandleAsync(new CreateItemCommand("Lab 01"), TestContext.Current.CancellationToken);

    var item = unitOfWork.Items.All.ShouldHaveSingleItem();
    response.ShouldBe(new CreateItemResponse(item.Id, "Lab 01", now));
}
```

For each handler, cover the success path, every expected exception, and the number of saves (one on success, zero on failure).

[`MappingConventionTests`](../../tests/Lab.UnitTests/Application/Mappings/MappingConventionTests.cs) discovers every `…Response` under `Features/<Feature>` and compiles a Mapster mapping from the entities in `Domain/<Feature>/Entities` with `RequireDestinationMemberSource = true`. A response property with no matching entity property fails the test.

## Architecture tests

| Test class | Rules |
| --- | --- |
| [`LayerDependencyTests`](../../tests/Lab.ArchitectureTests/Layers/LayerDependencyTests.cs) | Domain depends on nothing (including EF Core, ASP.NET Core, Mapster, FluentValidation); Application does not depend on Infrastructure, Api, EF Core or ASP.NET Core; Infrastructure does not depend on Api |
| [`FolderConventionTests`](../../tests/Lab.ArchitectureTests/Conventions/FolderConventionTests.cs) | Role suffix ↔ folder, interface locations, vertical-slice layout, handler and validator next to their message, behaviors in `Behaviors/` |
| [`MessagingConventionTests`](../../tests/Lab.ArchitectureTests/Conventions/MessagingConventionTests.cs) | Each message has exactly one handler; endpoints do not inject handlers |
| [`UnitOfWorkConventionTests`](../../tests/Lab.ArchitectureTests/Conventions/UnitOfWorkConventionTests.cs) | Repositories expose no `SaveChanges*`; every repository is a property of `IUnitOfWork`; feature types do not inject repositories |

Failure messages list the offending types and state the fix. When you add a new architectural role or rule, add it here so it stays enforced.

## Integration tests

### Against PostgreSQL

[`ApiFactory`](../../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) starts a `postgres:17-alpine` container with Testcontainers, points `ConnectionStrings:Database` at it, and hosts the API in memory with `WebApplicationFactory<Program>`. It is shared per test class through `IClassFixture<ApiFactory>`; both contexts' migrations are applied at startup because the factory runs in `Development`. It also sets a test `Jwt:SigningKey`, and `CreateAuthenticatedClientAsync()` returns a signed-in client: it registers an account and gets its token through the real `/auth/register` and `/auth/login` endpoints.

- [`ItemEndpointsTests`](../../tests/Lab.IntegrationTests/Endpoints/ItemEndpointsTests.cs): 201/200 round trip, 400, 404, 409, `/health`.
- [`UnitOfWorkTests`](../../tests/Lab.IntegrationTests/Persistence/UnitOfWorkTests.cs): scoped instances, no write before save, single commit, transaction commit and rollback. Each test writes in one DI scope and reads back in another.

Requirements: a running Docker daemon reachable by the current user. On CI, `ubuntu-latest` runners provide it. Use unique values (titles, ids) per test since the container is shared within a class.

### Without a database

[`ErrorApiFactory`](../../tests/Lab.IntegrationTests/Fixtures/ErrorApiFactory.cs) runs the API in `Production` with a dummy connection string and lets each test replace `ISender` with [`ThrowingSender`](../../tests/Lab.IntegrationTests/Fakes/ThrowingSender.cs). [`ErrorResponseTests`](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) uses it to verify the ProblemDetails contract for each exception type, including that a 500 leaks no message, type name or stack trace.

## Naming

Test methods describe behavior in the form `Subject_expected_behavior` (for example `HandleAsync_leve_NotFoundException_si_l_element_n_existe_pas`). Pass `TestContext.Current.CancellationToken` to async calls so test cancellation propagates.

## Coverage

CI runs the suites with `Microsoft.Testing.Extensions.CodeCoverage` and uploads Cobertura reports as the `coverage` artifact. Locally:

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```
