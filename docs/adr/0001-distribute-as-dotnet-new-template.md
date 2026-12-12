# ADR-0001: Distribute the solution as a `dotnet new` template package

- **Status:** Accepted; package layout superseded by [ADR-0002](0002-one-package-several-architecture-templates.md)
- **Date:** 2026-12-08 (revised 2026-12-12)

## Context

New services need the same baseline: .NET 10, nullable reference types, warnings as errors, Central Package Management, layered architecture with enforced rules, unit and integration tests with Testcontainers, a container image, Docker Compose and CI. Recreating this by hand takes hours per service and leads to drift between repositories.

## Options considered

1. **Start from `dotnet new webapi` each time**: no maintenance, but the baseline is rebuilt manually and diverges across services.
2. **GitHub template repository with a rename script**: one click to create a repository, then `scripts/rename.sh` to rename projects and namespaces. Limited to PascalCase names, requires GitHub, and leaves the script in the new repository.
3. **`dotnet new` template published on NuGet**: `dotnet new install` once, then `dotnet new yatt-clean -o Name`. Supports dotted names, works offline once installed, can be versioned and updated with `dotnet new update`, and can host several templates in one package.

## Decision

Option 3, while keeping the repository marked as a GitHub template (option 2) as a fallback. The repository root is the template content; `.template.config/template.json` defines it and `pack/Yatt.Templates.csproj` packages it.

## Consequences

- A new service starts with a green build, tests and CI in minutes.
- The template is validated on every push: CI packs it, generates a solution, builds it and runs its tests.
- Code must not hard-code the `Lab.` prefix where the generated value matters; tests derive namespaces from types.
- Maintainers must keep the exclusion lists of `template.json` and the packaging project in sync.
- Improvements to the template do not flow automatically into solutions already generated; they are applied by hand.
- In Development, the schema is created with `EnsureCreated` so the sample runs without setup. Generated solutions replace it with migrations once their model is defined.
