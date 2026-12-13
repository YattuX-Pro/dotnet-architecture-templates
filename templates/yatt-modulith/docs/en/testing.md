# Testing

[Français](../testing.md) | **English**

```bash
dotnet test --solution Lab.slnx
```

| Suite | Scope | Needs Docker |
| --- | --- | --- |
| [`Lab.UnitTests`](../../tests/Lab.UnitTests) | Shared kernel (mediator, behaviors, module registration, permissions and claims mapping, paging, outbox), each module's entities and validators | No |
| [`Lab.ArchitectureTests`](../../tests/Lab.ArchitectureTests) | Module boundaries, schemas, slice structure, one type per file, security confined to its folder, outbox and inbox, migrations, events | No |
| [`Lab.IntegrationTests`](../../tests/Lab.IntegrationTests) | Modules end to end (HTTP, calls between modules, PostgreSQL), events, error contract, security, health, migrations | Yes, for the Testcontainers-based tests |

All three suites use xUnit v3 on Microsoft.Testing.Platform and Shouldly. Module types are `internal`, so each module declares `InternalsVisibleTo` for the three test projects.

## Unit tests

Organized like the code: `Shared/` for the kernel, `Modules/<Name>/` for each module.

- **Mediator** ([`SenderTests`](../../tests/Lab.UnitTests/Shared/Messaging/SenderTests.cs)): a test message in the real DI container, pipeline order.
- **Module registration** ([`ModuleServiceCollectionExtensionsTests`](../../tests/Lab.UnitTests/Shared/Modules/ModuleServiceCollectionExtensionsTests.cs)): `AddModuleComponents()` finds a module's internal handlers, validators and endpoints, and only that module's.
- **Behaviors**: `LoggingBehavior` with a fake logger, `ValidationBehavior` with a real validator.
- **Events**: [`OutboxMessageTests`](../../tests/Lab.UnitTests/Shared/Events/OutboxMessageTests.cs) (message states, error truncation), [`IntegrationEventTypeRegistryTests`](../../tests/Lab.UnitTests/Shared/Events/IntegrationEventTypeRegistryTests.cs) (resolving a type from its name).
- **Security and paging**: [`PermissionPoliciesTests`](../../tests/Lab.UnitTests/Shared/Security/PermissionPoliciesTests.cs), [`ClaimsMappingTransformationTests`](../../tests/Lab.UnitTests/Api/Security/ClaimsMappingTransformationTests.cs), [`PagedResponseTests`](../../tests/Lab.UnitTests/Shared/Pagination/PagedResponseTests.cs).
- **Entities and validators**: `ItemTests` (including `RecordOrder`), `CreateItemValidatorTests`, `ListItemsValidatorTests`, `OrderTests`, `PlaceOrderValidatorTests`.

Handlers use EF Core directly; they are covered by the integration tests.

## Architecture tests

See [Architecture › Enforced rules](architecture.md#enforced-rules). Modules are discovered from the host's references (`Helpers/Solution.cs`) and names are derived from assemblies, so the tests keep working after the template renames the solution. Each `DbContext` schema is read from its EF Core model, without a database connection.

## Integration tests

- [`ApiFactory`](../../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) starts the host with every module against a `postgres:17-alpine` container (Testcontainers); each module's migrations are applied at startup and the outbox is read every 100 ms. `CreateWriterClient()` returns a client that sends a token with the `catalog:write` and `orders:write` scopes.
- [`TestJwt`](../../tests/Lab.IntegrationTests/Fixtures/TestJwt.cs) issues **real signed tokens** with a test-only key and configures the API to accept them. Validation (signature, issuer, audience, expiry) is the production one: nothing is bypassed.
- [`Eventually`](../../tests/Lab.IntegrationTests/Fixtures/Eventually.cs) repeats a read until a condition holds or a timeout expires: this is how an asynchronous effect is tested without a fixed `Task.Delay`.
- [`CatalogEndpointsTests`](../../tests/Lab.IntegrationTests/Modules/Catalog/CatalogEndpointsTests.cs): 201, 200, 400, 404, 409; [`ListItemsEndpointTests`](../../tests/Lab.IntegrationTests/Modules/Catalog/ListItemsEndpointTests.cs): paging, public access, capped page size.
- [`OrdersEndpointsTests`](../../tests/Lab.IntegrationTests/Modules/Orders/OrdersEndpointsTests.cs): ordering an existing item (call to `ICatalogApi`), unknown item, invalid quantity, missing order, and a check that each module has its tables (including outbox, inbox and migrations history) in its own schema.
- `Events/`: [`OrderPlacedEventTests`](../../tests/Lab.IntegrationTests/Events/OrderPlacedEventTests.cs) (an order increases the item's ordered quantity, the message is marked delivered, a double delivery has a single effect) and [`OutboxRetryTests`](../../tests/Lab.IntegrationTests/Events/OutboxRetryTests.cs) (a failing subscriber: retries up to `MaxAttempts`, error kept).
- `Security/`: [`AuthorizationTests`](../../tests/Lab.IntegrationTests/Security/AuthorizationTests.cs) (401, 403 with another module's permission, 201), [`EndpointSecurityConventionTests`](../../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) (no write endpoint without authorization), [`RateLimitingTests`](../../tests/Lab.IntegrationTests/Security/RateLimitingTests.cs) (429 and `Retry-After`), [`CorsTests`](../../tests/Lab.IntegrationTests/Security/CorsTests.cs).
- [`HealthEndpointsTests`](../../tests/Lab.IntegrationTests/Health/HealthEndpointsTests.cs): `/health/live` and `/health/ready`, with and without a reachable database.
- `Persistence/`: [`MigrationTests`](../../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs) (for each `DbContext`: migrations applied, no model change without a migration) and [`UniqueTitleTests`](../../tests/Lab.IntegrationTests/Persistence/UniqueTitleTests.cs) (the unique index rejects a duplicate).
- [`ErrorResponseTests`](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs): error contract without a database.

## Coverage

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```
