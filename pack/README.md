# Yatt.Templates

`dotnet new` templates for production-ready .NET 10 services. One package, one template per architecture style.

| Template | Short name | Description |
| --- | --- | --- |
| Clean Architecture API | `yatt-clean` | Minimal API with Domain, Application, Infrastructure and Api layers, an in-house mediator with logging and validation behaviors, ProblemDetails error handling, EF Core and PostgreSQL with migrations and a Unit of Work, ASP.NET Core Identity and JWT authentication in a dedicated Identity project, and unit, architecture and integration tests (Testcontainers). |
| Vertical Slice Architecture API | `yatt-vsa` | Minimal API organized by use case: each slice holds its endpoint, message, validator and handler in its own folder, one file per type, and uses EF Core directly. In-house mediator with logging and validation behaviors, ProblemDetails error handling, PostgreSQL with EF Core migrations, JWT authentication independent of the identity provider (Keycloak, Entra ID, Auth0... by configuration) with permission policies, rate limiting, OpenTelemetry, liveness and readiness probes, and unit, architecture (slice isolation) and integration tests (Testcontainers). |
| Modular monolith | `yatt-modulith` | One host composing independent modules (Catalog and Orders in the sample): internal types, vertical slices inside each module (one file per type), public Contracts projects for inter-module calls, one PostgreSQL schema, DbContext and set of EF Core migrations per module, integration events between modules with a transactional outbox and idempotent inbox, shared kernel with mediator and ProblemDetails, JWT authentication independent of the identity provider with per-module permission policies, rate limiting, OpenTelemetry, liveness and readiness probes, and unit, architecture (module boundaries) and integration tests (Testcontainers). |

Every template generates a complete solution: Central Package Management, nullable reference types, warnings as errors, Dockerfile, Docker Compose, GitHub Actions CI and Dependabot.

## Which one?

- `yatt-vsa`: most APIs, one team, independent use cases. The recommended starting point.
- `yatt-clean`: rich, long-lived business rules, or an API that manages its own user accounts.
- `yatt-modulith`: several business domains or several teams in one deployment, with a path to separate services.

Full guide: [Choosing an architecture](https://github.com/YattuX-Pro/dotnet-architecture-templates/blob/main/docs/en/choosing-an-architecture.md).

## Install

```bash
dotnet new install Yatt.Templates
dotnet new list yatt
```

## Create a solution

```bash
dotnet new yatt-clean -o Contoso.Orders    # or yatt-vsa, yatt-modulith
cd Contoso.Orders
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

The name passed to `-n` or `-o` replaces the `Lab.` prefix in the solution, project names, folders and namespaces.

Requirements: .NET SDK 10 and Docker (PostgreSQL and integration tests).

## Update or uninstall

```bash
dotnet new update
dotnet new uninstall Yatt.Templates
```

## Documentation

Source code and full documentation: https://github.com/YattuX-Pro/dotnet-architecture-templates
