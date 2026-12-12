# Testing

[Français](../testing.md) | **English**

```bash
dotnet test --solution Lab.slnx
```

| Suite | Scope | Needs Docker |
| --- | --- | --- |
| [`Lab.UnitTests`](../../tests/Lab.UnitTests) | Entities, validators, behaviors, mediator, endpoint discovery | No |
| [`Lab.ArchitectureTests`](../../tests/Lab.ArchitectureTests) | Slice isolation, slice structure, `Common/` folders | No |
| [`Lab.IntegrationTests`](../../tests/Lab.IntegrationTests) | Slices end to end (HTTP, handler, PostgreSQL), error contract | Yes, for the Testcontainers-based tests |

All three suites use xUnit v3 on Microsoft.Testing.Platform, with Shouldly for assertions.

## Unit tests

They touch neither HTTP nor the database:

- **Entities** ([`ItemTests`](../../tests/Lab.UnitTests/Domain/Items/ItemTests.cs)): creation, business rules, `DomainException`.
- **Validators** ([`CreateItemValidatorTests`](../../tests/Lab.UnitTests/Features/Items/CreateItem/CreateItemValidatorTests.cs)) with `FluentValidation.TestHelper`.
- **Behaviors**: `LoggingBehavior` with a fake logger, `ValidationBehavior` with the real validators.
- **Mediator** ([`SenderTests`](../../tests/Lab.UnitTests/Common/Messaging/SenderTests.cs)): a test message and handler in the real DI container; pipeline order; registration of the slices' handlers and validators.

Handlers are not unit tested: they use EF Core directly, and a fake `DbContext` would test the fake rather than the queries. They are covered by integration tests against a real PostgreSQL.

## Architecture tests

Written with NetArchTest and reflection, they check the rules listed in [Architecture › Enforced rules](architecture.md#enforced-rules). Namespaces are derived from types, never hard-coded, so the tests keep working after the template renames the solution.

## Integration tests

- [`ApiFactory`](../../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) starts the API in memory with `WebApplicationFactory` against a `postgres:17-alpine` container started by Testcontainers. The schema is created at startup (Development environment).
- [`ItemEndpointsTests`](../../tests/Lab.IntegrationTests/Features/Items/ItemEndpointsTests.cs) covers each slice: 201, 200, 400, 404, 409, health.
- [`ErrorResponseTests`](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) checks the error contract without a database, using an `ISender` that throws the chosen exception (see [Error handling › Testing](error-handling.md#testing)).

## Coverage

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```

CI uploads the Cobertura reports as an artifact.
