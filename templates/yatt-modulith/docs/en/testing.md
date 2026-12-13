# Testing

[Français](../testing.md) | **English**

```bash
dotnet test --solution Lab.slnx
```

| Suite | Scope | Needs Docker |
| --- | --- | --- |
| [`Lab.UnitTests`](../../tests/Lab.UnitTests) | Shared kernel (mediator, behaviors, module registration), each module's entities and validators | No |
| [`Lab.ArchitectureTests`](../../tests/Lab.ArchitectureTests) | Module boundaries, schemas, slice structure | No |
| [`Lab.IntegrationTests`](../../tests/Lab.IntegrationTests) | Modules end to end (HTTP, calls between modules, PostgreSQL), error contract | Yes, for the Testcontainers-based tests |

All three suites use xUnit v3 on Microsoft.Testing.Platform and Shouldly. Module types are `internal`, so each module declares `InternalsVisibleTo` for the three test projects.

## Unit tests

Organized like the code: `Shared/` for the kernel, `Modules/<Name>/` for each module.

- **Mediator** ([`SenderTests`](../../tests/Lab.UnitTests/Shared/Messaging/SenderTests.cs)): a test message in the real DI container, pipeline order.
- **Module registration** ([`ModuleServiceCollectionExtensionsTests`](../../tests/Lab.UnitTests/Shared/Modules/ModuleServiceCollectionExtensionsTests.cs)): `AddModuleComponents()` finds a module's internal handlers, validators and endpoints, and only that module's.
- **Behaviors**: `LoggingBehavior` with a fake logger, `ValidationBehavior` with a real validator.
- **Entities and validators**: `ItemTests`, `CreateItemValidatorTests`, `OrderTests`, `PlaceOrderValidatorTests`.

Handlers use EF Core directly; they are covered by the integration tests.

## Architecture tests

See [Architecture › Enforced rules](architecture.md#enforced-rules). Modules are discovered from the host's references (`Helpers/Solution.cs`) and names are derived from assemblies, so the tests keep working after the template renames the solution. Each `DbContext` schema is read from its EF Core model, without a database connection.

## Integration tests

- [`ApiFactory`](../../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) starts the host with every module against a `postgres:17-alpine` container (Testcontainers); each module's tables are created at startup.
- [`CatalogEndpointsTests`](../../tests/Lab.IntegrationTests/Modules/Catalog/CatalogEndpointsTests.cs): 201, 200, 400, 404, 409, health.
- [`OrdersEndpointsTests`](../../tests/Lab.IntegrationTests/Modules/Orders/OrdersEndpointsTests.cs): ordering an existing item (call to `ICatalogApi`), unknown item, invalid quantity, missing order, and a check that each module has its tables in its own schema.
- [`ErrorResponseTests`](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs): error contract without a database.

## Coverage

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```
