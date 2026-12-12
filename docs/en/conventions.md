# Conventions

[Français](../conventions.md) | **English**

## Code layout

- One type per file; the file is named after the type.
- File-scoped namespaces; the namespace matches the folder path.
- A folder contains types of a single role, named after that role (`Entities`, `Repositories`, `Behaviors`, `ExceptionHandlers`, …).
- Application use cases are vertical slices: `Features/<Feature>/Commands/<UseCase>/` and `Features/<Feature>/Queries/<UseCase>/`.
- Each layer exposes one `DependencyInjection` class with an `Add<Layer>()` extension method; it is the only file at the project root.

These rules are enforced by the architecture tests described in [Architecture › Enforced conventions](architecture.md#enforced-conventions).

## Naming

| Kind | Pattern | Example |
| --- | --- | --- |
| Command | `<Verb><Noun>Command` | `CreateItemCommand` |
| Query | `Get<Noun>Query`, `List<Nouns>Query` | `GetItemQuery` |
| Handler | `<Message>Handler` | `CreateItemCommandHandler` |
| Validator | `<Message>Validator` | `CreateItemCommandValidator` |
| Response | `<UseCase>Response` | `CreateItemResponse` |
| Repository | `I<Entity>Repository` / `<Entity>Repository` | `IItemRepository` |
| EF configuration | `<Entity>Configuration` | `ItemConfiguration` |
| Endpoints | `<Entity>Endpoints`, `Map<Entity>Endpoints()` | `ItemEndpoints` |
| Exception handler | `<Exception>Handler` | `NotFoundExceptionHandler` |

## C# style

- `sealed` by default for classes and records; `internal` for implementation types that other layers do not need (repositories, Unit of Work, endpoints, exception handlers).
- Primary constructors for dependency injection.
- Records for messages and responses.
- Async methods end in `Async` and accept a `CancellationToken` as their last parameter, propagated to every call.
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

Commits follow [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): summary`, where `type` is one of `feat`, `fix`, `docs`, `refactor`, `test`, `build`, `ci`, `chore`. Pull requests are squash-merged so the history on `develop` has one conventional commit per change.

## Versioning

The template package follows [Semantic Versioning](https://semver.org/). See [Template packaging › Releasing](template-packaging.md#releasing).
