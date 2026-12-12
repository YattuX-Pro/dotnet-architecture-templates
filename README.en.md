# .NET Clean Architecture Template

[Français](README.md) | **English**

[![CI](https://github.com/YattuX-Pro/dotnet-clean-architecture-template/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/YattuX-Pro/dotnet-clean-architecture-template/actions/workflows/ci.yml)
[![Template package](https://github.com/YattuX-Pro/dotnet-clean-architecture-template/actions/workflows/template-package.yml/badge.svg?branch=main)](https://github.com/YattuX-Pro/dotnet-clean-architecture-template/actions/workflows/template-package.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A production-ready `dotnet new` template for building HTTP APIs on .NET 10 with Clean Architecture, CQRS-style use cases, a dependency-free mediator, and enforced architectural rules.

```bash
dotnet new install Yatt.Templates
dotnet new yatt-clean -o Contoso.Orders
```

## Features

- **Clean Architecture** in four projects (Domain, Application, Infrastructure, Api), with the dependency rule enforced by tests.
- **Vertical slices**: each use case lives in `Features/<Feature>/Commands|Queries/<UseCase>/` with its message, handler, validator and response.
- **In-house mediator** (`ISender`) with an ordered pipeline of behaviors: structured logging and FluentValidation out of the box. No MediatR dependency.
- **Consistent error contract**: typed exceptions mapped to RFC 9457 `ProblemDetails` (400, 404, 409, 500) with `instance` and `traceId` on every response.
- **Unit of Work** over EF Core and PostgreSQL: repositories stage changes, one `SaveChangesAsync` per use case, explicit transactions when needed.
- **Mapster** with zero per-feature configuration, guarded by a convention test.
- **Three test suites**: unit, architecture (NetArchTest) and integration (WebApplicationFactory + Testcontainers).
- **Engineering baseline**: Central Package Management, nullable reference types, warnings as errors, latest analyzers, Dockerfile, Docker Compose, GitHub Actions CI and Dependabot.

## Quick start

**Requirements:** [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) and Docker (for PostgreSQL and the integration tests).

```bash
# Install the template (once per machine)
dotnet new install Yatt.Templates

# Create a solution; the name replaces the "Lab." prefix in projects, folders and namespaces
dotnet new yatt-clean -o Contoso.Orders
cd Contoso.Orders

# Run the API and PostgreSQL in containers
docker compose -f deploy/docker-compose.yml up --build
# API: http://localhost:8080   OpenAPI: /openapi/v1.json   Health: /health
```

Run the API from your IDE or the CLI instead, with only the database in Docker:

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Contoso.Orders.Api        # http://localhost:5080
```

Build and test:

```bash
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

Ready-made requests are in `src/<Name>.Api/<Name>.Api.http`. See [Getting started](docs/en/getting-started.md) for the first steps after generation (replacing the sample entity, adding the first migration).

## Architecture

```mermaid
flowchart LR
    Api["Api<br/>Minimal APIs, exception handlers,<br/>OpenAPI, health checks"] --> Application
    Api --> Infrastructure
    Infrastructure["Infrastructure<br/>EF Core, PostgreSQL,<br/>Unit of Work, repositories"] --> Application
    Application["Application<br/>ISender, pipeline behaviors,<br/>Features (commands, queries)"] --> Domain
    Infrastructure -.->|"implements ports"| Domain
    Domain["Domain<br/>entities, business rules,<br/>ports, exceptions — no packages"]
```

A request goes through an endpoint, which only knows `ISender`. The sender runs the message through the pipeline (`LoggingBehavior` → `ValidationBehavior`) and then its single handler. Handlers work with domain entities and `IUnitOfWork`; any exception they raise is translated into a `ProblemDetails` response by the Api layer.

Details, sequence diagrams and the dependency rules: [docs/en/architecture.md](docs/en/architecture.md).

## Project structure

```
├── src/
│   ├── Lab.Domain/             Entities, business rules, ports (IUnitOfWork, repositories), exceptions
│   ├── Lab.Application/        Mediator, pipeline behaviors, Features/<Feature>/Commands|Queries
│   ├── Lab.Infrastructure/     EF Core DbContext, configurations, repositories, Unit of Work
│   └── Lab.Api/                Composition root, endpoints, exception handlers, Dockerfile
├── tests/
│   ├── Lab.UnitTests/          Domain and handlers, in-memory fakes, no database
│   ├── Lab.ArchitectureTests/  Layer dependencies and folder/naming conventions
│   └── Lab.IntegrationTests/   Full HTTP pipeline against PostgreSQL (Testcontainers)
├── deploy/docker-compose.yml   API + PostgreSQL for local runs
├── docs/                       Reference documentation and ADRs
├── Directory.Build.props       Shared build settings
└── Directory.Packages.props    Central package versions
```

`Lab` is the template's placeholder name. In a generated solution it becomes the name passed to `-n`/`-o`.

## Adding a feature

A use case is one folder. For a `RenameItem` command:

```
src/Lab.Application/Features/Items/Commands/RenameItem/
├── RenameItemCommand.cs            record RenameItemCommand(...) : IRequest<RenameItemResponse>
├── RenameItemCommandHandler.cs     IRequestHandler<RenameItemCommand, RenameItemResponse>
├── RenameItemCommandValidator.cs   AbstractValidator<RenameItemCommand> (optional)
└── RenameItemResponse.cs           property names match the entity; Mapster needs no configuration
```

Then map an endpoint that calls `sender.SendAsync(...)`. Handlers and validators are registered automatically, and the pipeline applies with no extra wiring. The architecture tests fail the build if a type is in the wrong folder, a message has zero or several handlers, or a handler injects a repository instead of `IUnitOfWork`.

Full walkthrough, including a new aggregate with its repository: [docs/en/adding-a-feature.md](docs/en/adding-a-feature.md).

## Documentation

| Topic | Description |
| --- | --- |
| [Getting started](docs/en/getting-started.md) | Install, generate, run, first steps on a new solution |
| [Architecture](docs/en/architecture.md) | Layers, dependency rule, request flow, folder conventions |
| [Mediator and pipeline](docs/en/mediator-and-pipeline.md) | `ISender`, handlers, behaviors, validation, writing a new behavior |
| [Adding a feature](docs/en/adding-a-feature.md) | Step-by-step: commands, queries, validators, endpoints, tests |
| [Error handling](docs/en/error-handling.md) | Exception types, ProblemDetails contract, logging levels |
| [Persistence](docs/en/persistence.md) | Unit of Work, repositories, EF Core configuration, transactions, migrations |
| [Testing](docs/en/testing.md) | Test suites, fakes, Testcontainers, coverage |
| [Configuration](docs/en/configuration.md) | Settings, environments, Docker, build and package management |
| [Template packaging](docs/en/template-packaging.md) | `template.json`, packing, local testing, releasing to NuGet |
| [Conventions](docs/en/conventions.md) | Code layout, naming, branching and commit conventions |
| [Architecture decision records](docs/adr/README.md) | Why the main design choices were made |

## Tech stack

| Area | Choice |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core Minimal APIs |
| Persistence | EF Core 10, Npgsql, PostgreSQL 17 |
| Validation | FluentValidation 12 |
| Mapping | Mapster 10 |
| API description | `Microsoft.AspNetCore.OpenApi` |
| Testing | xUnit v3 on Microsoft.Testing.Platform, Shouldly, NetArchTest, Testcontainers |
| Delivery | Docker multi-stage image, Docker Compose, GitHub Actions, Dependabot |

## Testing

```bash
dotnet test --solution Lab.slnx
```

| Suite | Scope | Needs Docker |
| --- | --- | --- |
| `Lab.UnitTests` | Domain rules, handlers, behaviors, sender, mapping conventions | No |
| `Lab.ArchitectureTests` | Layer dependencies, folder conventions, mediator and Unit of Work rules | No |
| `Lab.IntegrationTests` | HTTP endpoints, error contract, Unit of Work against a real PostgreSQL | Yes, for the Testcontainers-based tests |

See [docs/en/testing.md](docs/en/testing.md).

## Continuous integration

| Workflow | Trigger | What it does |
| --- | --- | --- |
| [CI](.github/workflows/ci.yml) | Push to `main`/`develop`, pull requests | Restore, build (Release), run all tests with Cobertura coverage, build the Docker image |
| [Template package](.github/workflows/template-package.yml) | Push, pull requests, `v*.*.*` tags | Pack `Yatt.Templates`, generate a solution from it, build and test it, publish to nuget.org on tags |

The template-package workflow is excluded from generated solutions; the CI workflow is included.

## Contributing

Contributions are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) for the branching model, commit conventions and the checks a pull request must pass.

## License

Released under the [MIT License](LICENSE).
