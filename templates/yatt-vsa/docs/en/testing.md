# Testing

[Français](../testing.md) | **English**

```bash
dotnet test --solution Lab.slnx
```

| Suite | Scope | Needs Docker |
| --- | --- | --- |
| [`Lab.UnitTests`](../../tests/Lab.UnitTests) | Entities, validators, behaviors, mediator, endpoint discovery, permissions and claims mapping, paging | No |
| [`Lab.ArchitectureTests`](../../tests/Lab.ArchitectureTests) | Slice isolation, slice structure, one type per file, security confined to `Common/Security`, `Common/` folders, migrations location | No |
| [`Lab.IntegrationTests`](../../tests/Lab.IntegrationTests) | Slices end to end (HTTP, handler, PostgreSQL), error contract, security, health, migrations | Yes, for the Testcontainers-based tests |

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

- [`ApiFactory`](../../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) starts the API in memory with `WebApplicationFactory` against a `postgres:17-alpine` container started by Testcontainers. Migrations are applied at startup (Development environment). `CreateWriterClient()` returns a client that sends a token with the `items:write` scope.
- [`TestJwt`](../../tests/Lab.IntegrationTests/Fixtures/TestJwt.cs) issues **real signed tokens** with a test-only key and configures the API to accept them. Validation (signature, issuer, audience, expiry) is the production one: nothing is bypassed.
- [`ItemEndpointsTests`](../../tests/Lab.IntegrationTests/Features/Items/ItemEndpointsTests.cs) and [`ListItemsEndpointTests`](../../tests/Lab.IntegrationTests/Features/Items/ListItemsEndpointTests.cs) cover each slice: 201, 200, 400, 404, 409, paging.
- [`ErrorResponseTests`](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) checks the error contract without a database, using an `ISender` that throws the chosen exception (see [Error handling › Testing](error-handling.md#testing)).
- `Security/`: [`AuthorizationTests`](../../tests/Lab.IntegrationTests/Security/AuthorizationTests.cs) (401, 403, 201), [`ClaimsMappingTests`](../../tests/Lab.IntegrationTests/Security/ClaimsMappingTests.cs) (Keycloak-style and Auth0-style tokens, forged claim ignored), [`EndpointSecurityConventionTests`](../../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) (no write endpoint without authorization), [`RateLimitingTests`](../../tests/Lab.IntegrationTests/Security/RateLimitingTests.cs) (429 and `Retry-After`), [`CorsTests`](../../tests/Lab.IntegrationTests/Security/CorsTests.cs).
- [`HealthEndpointsTests`](../../tests/Lab.IntegrationTests/Health/HealthEndpointsTests.cs): `/health/live` and `/health/ready`, with and without a reachable database.
- `Persistence/`: [`MigrationTests`](../../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs) (all migrations applied, no model change without a migration) and [`UniqueTitleTests`](../../tests/Lab.IntegrationTests/Persistence/UniqueTitleTests.cs) (the unique index rejects a duplicate).

## Coverage

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```

CI uploads the Cobertura reports as an artifact.
