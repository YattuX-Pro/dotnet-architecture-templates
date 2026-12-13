# Conventions

[Français](../conventions.md) | **English**

## Code organization

- One project per module (`Lab.Modules.<Name>`) and, when another module needs it, a contracts project (`Lab.Modules.<Name>.Contracts`).
- In a module, everything is `internal` except the `<Name>Module` class, which exposes `Add<Name>Module()` and the `Schema` constant.
- In a module: `Features/<UseCase>/` for each slice, with one file per type (command or query, DTOs, validator, handler, endpoint), `Domain/` for entities, `Persistence/` for the `DbContext` and its configurations, `PublicApi/` for the contract implementations.
- One type per file, everywhere, named after the type. No exception, slices included.
- File-scoped namespaces; the namespace matches the folder path.
- `Lab.Shared` holds only technical code used by several modules; no business rules.

These rules are enforced by the architecture tests described in [Architecture › Enforced rules](architecture.md#enforced-rules).

## Naming

| Type | Pattern | Example |
| --- | --- | --- |
| Module project | `Lab.Modules.<Name>` | `Lab.Modules.Orders` |
| Contracts project | `Lab.Modules.<Name>.Contracts` | `Lab.Modules.Catalog.Contracts` |
| Entry point | `<Name>Module`, `Add<Name>Module()` | `CatalogModule` |
| Contract | `I<Name>Api` | `ICatalogApi` |
| Schema | lowercase module name | `catalog` |
| Routes | prefixed by the module | `/catalog/items`, `/orders` |
| Slice (folder and file) | `<Verb><Noun>` | `PlaceOrder` |
| Message, response | `<UseCase>Command`, `<UseCase>Query`, `<UseCase>Response` | `PlaceOrderCommand` |
| Validator, handler, endpoint | `<UseCase>Validator`, `<UseCase>Handler`, `<UseCase>Endpoint` | `PlaceOrderHandler` |
| `DbContext` | `<Name>DbContext` | `OrdersDbContext` |

## C# style

- `sealed` by default for classes and records; `internal` for every module type except its entry point.
- Primary constructors for dependency injection.
- Records for messages and responses.
- Async methods end with `Async` and take a `CancellationToken` as the last parameter, passed to every call.
- Guard public entry points with `ArgumentNullException.ThrowIfNull`.
- Use `TimeProvider` instead of `DateTime.UtcNow` / `DateTimeOffset.UtcNow`.
- Prefer `LoggerMessage` source generators or structured templates; never interpolate values into log messages.

Formatting rules are defined in [`.editorconfig`](../../.editorconfig). Run `dotnet format` before committing.

## Branching

| Branch | Purpose |
| --- | --- |
| `main` | Released versions; tags `vX.Y.Z` are created here |
| `develop` | Integration branch; every change lands here through a pull request |
| `feat/*`, `fix/*`, `docs/*`, `refactor/*`, `chore/*` | Short-lived work branches from `develop` |

## Commits

Commits follow [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): summary`, where `type` is one of `feat`, `fix`, `docs`, `refactor`, `test`, `build`, `ci`, `chore`. Pull requests are squash-merged.

## Versioning

Releases follow [Semantic Versioning](https://semver.org/) and are tagged `vX.Y.Z` on `main`.
