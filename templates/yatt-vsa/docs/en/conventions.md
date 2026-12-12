# Conventions

[Français](../conventions.md) | **English**

## Code organization

- One slice per folder: `Features/<Feature>/<UseCase>/<UseCase>.cs` groups the message, response, validator, handler and endpoint of the use case. This is the only exception to the one-type-per-file rule.
- Everywhere else (`Domain/`, `Common/`), one type per file, named after the type.
- File-scoped namespaces; the namespace matches the folder path.
- Under `Common/`, one folder per technical role (`Messaging`, `Behaviors`, `Endpoints`, `Exceptions`, `ExceptionHandlers`, `Persistence`).
- Each technical area exposes an `Add<Area>()` extension method (`AddMessaging`, `AddPersistence`, `AddEndpoints`) called from `Program.cs`.

These rules are enforced by the architecture tests described in [Architecture › Enforced rules](architecture.md#enforced-rules).

## Naming

| Type | Pattern | Example |
| --- | --- | --- |
| Slice (folder and file) | `<Verb><Noun>` | `CreateItem` |
| Command | `<UseCase>Command` | `CreateItemCommand` |
| Query | `<UseCase>Query` | `GetItemQuery` |
| Response | `<UseCase>Response` | `CreateItemResponse` |
| Validator | `<UseCase>Validator` | `CreateItemValidator` |
| Handler | `<UseCase>Handler` | `CreateItemHandler` |
| Endpoint | `<UseCase>Endpoint` | `CreateItemEndpoint` |
| EF configuration | `<Entity>Configuration` | `ItemConfiguration` |
| Exception handler | `<Exception>Handler` | `NotFoundExceptionHandler` |

## C# style

- `sealed` by default for classes and records.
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
