# Yatt.Templates

`dotnet new` templates for production-ready .NET 10 services.

| Template | Short name | Description |
| --- | --- | --- |
| Clean Architecture API | `yatt-clean` | Minimal API on .NET 10 with Domain, Application, Infrastructure and Api layers, an in-house mediator with logging and validation behaviors, ProblemDetails error handling, EF Core and PostgreSQL with a Unit of Work, and unit, architecture and integration tests (Testcontainers). Includes Dockerfile, Docker Compose and GitHub Actions CI. |

## Install

```bash
dotnet new install Yatt.Templates
```

## Create a solution

```bash
dotnet new yatt-clean -o Contoso.Orders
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

Source code and full documentation: https://github.com/YattuX-Pro/dotnet-clean-architecture-template
