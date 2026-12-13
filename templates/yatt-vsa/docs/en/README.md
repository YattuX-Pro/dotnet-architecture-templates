# Documentation

[Français](../README.md) | **English**

| Page | Content |
| --- | --- |
| [Getting started](getting-started.md) | Prerequisites, generating a solution, running locally, first steps |
| [Architecture](architecture.md) | Slice anatomy, `Common/` and `Domain/`, request flow, enforced rules |
| [Adding a feature](adding-a-feature.md) | New slice on an existing feature; new feature with its entity |
| [Persistence](persistence.md) | `AppDbContext` in handlers, reads, writes, transactions, paging, migrations |
| [Security](security.md) | JWT tokens, permissions, switching authentication servers (Keycloak, Entra ID, Auth0...), rate limiting, CORS, middleware order |
| [Observability](observability.md) | OpenTelemetry traces, metrics and logs, JSON logs, health probes |
| [Error handling](error-handling.md) | Exception types, exception handlers, ProblemDetails contract |
| [Testing](testing.md) | Unit, architecture and integration suites; Testcontainers; coverage |
| [Configuration](configuration.md) | Settings, environments, ports, Docker, build settings, package management |
| [Conventions](conventions.md) | Code organization, naming, C# style, branching, commits, versioning |
| [Choosing an architecture](https://github.com/YattuX-Pro/dotnet-architecture-templates/blob/main/docs/en/choosing-an-architecture.md) | When to prefer this template over `yatt-clean`, `yatt-vsa` or `yatt-modulith`, and how to move from one to another (package guide) |
| [Architecture decision records](../adr/README.md) | Documented design decisions |
