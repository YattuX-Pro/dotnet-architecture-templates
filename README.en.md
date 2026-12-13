# Yatt.Templates

[Français](README.md) | **English**

[![CI](https://github.com/YattuX-Pro/dotnet-architecture-templates/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/YattuX-Pro/dotnet-architecture-templates/actions/workflows/ci.yml)
[![Package NuGet](https://github.com/YattuX-Pro/dotnet-architecture-templates/actions/workflows/template-package.yml/badge.svg?branch=main)](https://github.com/YattuX-Pro/dotnet-architecture-templates/actions/workflows/template-package.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

Production-ready `dotnet new` templates to start a .NET 10 service in the architecture style of your choice. One NuGet package, one template per architecture.

```bash
dotnet new install Yatt.Templates
dotnet new list yatt
```

## Templates

| Template | Short name | Use it for | Documentation |
| --- | --- | --- | --- |
| Clean Architecture | `yatt-clean` | APIs whose domain must stay isolated from infrastructure, in layers (Domain, Application, Infrastructure, Api) with a dedicated Identity project (ASP.NET Core Identity + JWT) and a dependency rule enforced by tests | [templates/yatt-clean](templates/yatt-clean/README.en.md) |
| Vertical Slice Architecture | `yatt-vsa` | APIs organized by use case: each slice groups endpoint, message, validator and handler in its own folder, one file per type, uses EF Core directly and depends on no other slice; JWT security independent of the identity provider | [templates/yatt-vsa](templates/yatt-vsa/README.en.md) |
| Modular monolith | `yatt-modulith` | Applications split into independent modules (one project, one PostgreSQL schema and public contracts per module) in a single deployment, with vertical slices inside each module (one file per type), integration events between modules (outbox, inbox) and JWT security independent of the identity provider | [templates/yatt-modulith](templates/yatt-modulith/README.en.md) |

## Which template should I choose?

- **`yatt-vsa`** for most APIs: one team, independent use cases, shipping quickly. It is the recommended starting point when in doubt.
- **`yatt-clean`** when business rules are rich and must outlive the frameworks, or when the API manages its own user accounts.
- **`yatt-modulith`** when the product covers several business domains, several teams work on it, or you expect to extract services later.

The [Choosing an architecture](docs/en/choosing-an-architecture.md) guide details the criteria (team and project size, trade-offs, common mistakes) and explains how to move from one template to another as the project evolves.

## What every template provides

- A complete, buildable .NET 10 solution with an end-to-end sample to replace with your first use case.
- Three test suites: unit, architecture (the rules of the chosen style fail the build when broken) and integration against a real PostgreSQL (Testcontainers).
- A uniform `ProblemDetails` error contract (RFC 9457).
- An engineering baseline: Central Package Management, nullable reference types, warnings as errors, latest analyzers.
- Delivery: multi-stage Dockerfile, Docker Compose, GitHub Actions workflow and Dependabot.
- Reference documentation in French and English, shipped inside the generated solution.

## Quick start

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Docker (for PostgreSQL and integration tests).

```bash
dotnet new install Yatt.Templates
dotnet new yatt-clean -o Contoso.Orders
cd Contoso.Orders
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

The value of `-n` (or of `-o` when `-n` is omitted) replaces the `Lab.` prefix in the solution, projects, folders and namespaces.

| Command | Purpose |
| --- | --- |
| `dotnet new list yatt` | List the installed templates of the package |
| `dotnet new update` | Update installed templates to their latest published version |
| `dotnet new uninstall Yatt.Templates` | Remove the package |

## Repository layout

```
├── templates/
│   ├── yatt-clean/                 Clean Architecture template: a complete solution, its docs and CI
│   │   └── .template.config/       Template definition for dotnet new
│   ├── yatt-vsa/                   Vertical Slice Architecture template
│   └── yatt-modulith/              Modular monolith template
├── pack/
│   ├── Yatt.Templates.csproj       Packaging project: packs every folder under templates/
│   └── README.md                   README shown on nuget.org
├── docs/                           Architecture selection guide, maintainer documentation (packaging, releasing), package ADRs
└── .github/workflows/
    ├── ci.yml                      Build and test the sources of every template
    └── template-package.yml        Pack, smoke-test every template, publish to nuget.org
```

Each folder under `templates/` is a self-contained solution: open, build and test it directly under the placeholder name `Lab`.

## Continuous integration

| Workflow | Trigger | What it does |
| --- | --- | --- |
| [CI](.github/workflows/ci.yml) | Push to `main`/`develop`, pull requests | For each template: restore, Release build, all tests with coverage, Docker image builds |
| [Package NuGet](.github/workflows/template-package.yml) | Push, pull requests, `v*.*.*` tags | Pack `Yatt.Templates`, generate a solution from each template, check the renaming, build and test it, publish to nuget.org on tags |

A new folder under `templates/` is picked up automatically by both workflows and by Dependabot.

## Documentation

| Topic | Description |
| --- | --- |
| [Choosing an architecture](docs/en/choosing-an-architecture.md) | Why and when to choose `yatt-vsa`, `yatt-clean` or `yatt-modulith`, trade-offs, team size, moving from one to another |
| [Packaging and releasing](docs/en/template-packaging.md) | Package layout, adding a template, local testing, CI, publishing to nuget.org |
| [Architecture decision records](docs/adr/README.md) | Decisions about the package |
| [Clean Architecture](templates/yatt-clean/docs/en/README.md) | Reference documentation of the `yatt-clean` template |
| [Vertical Slice Architecture](templates/yatt-vsa/docs/en/README.md) | Reference documentation of the `yatt-vsa` template |
| [Modular monolith](templates/yatt-modulith/docs/en/README.md) | Reference documentation of the `yatt-modulith` template |

## Contributing

Contributions are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) for the branching model, commit conventions and the checks a pull request must pass.

By taking part in the project, you agree to follow the [code of conduct](CODE_OF_CONDUCT.md) (Contributor Covenant 2.1).

## Security

Never report a security vulnerability in a public issue. Use GitHub private reporting (**Security** tab, then **Report a vulnerability**). Supported versions and how a report is handled are described in [SECURITY.md](SECURITY.md).

## License

Released under the [MIT License](LICENSE).
