# ADR-0002: Ship several architecture templates in one package

- **Status:** Accepted
- **Date:** 2026-12-12

## Context

`Yatt.Templates` started with a single template, Clean Architecture, whose content was the repository root. Other architecture styles are needed for services of different shapes: Vertical Slice Architecture for feature-centric APIs, and a modular monolith for larger systems split into bounded contexts. They share the same engineering baseline (SDK, build settings, error contract, test suites, Docker, CI) but differ in project layout and architecture rules.

## Options considered

1. **One package and one repository per template**: independent versions, but the baseline is duplicated across repositories, and users install and update several packages.
2. **One package with several templates, the first one at the repository root**: no move for the existing template, but the root mixes one template with repository tooling and every new template is treated differently.
3. **One package with several templates, each under `templates/<short name>/`**: every template is a self-contained solution in its own folder; the packaging project, the workflows and Dependabot discover folders automatically.

## Decision

Option 3. The package id stays `Yatt.Templates`, short names use the `yatt-` prefix (`yatt-clean`, then `yatt-vsa`, `yatt-modulith`), and each template folder follows the conventions in [Packaging and releasing](../en/template-packaging.md#template-conventions).

## Consequences

- `dotnet new install Yatt.Templates` installs every style; `dotnet new list yatt` shows them.
- Adding a template is adding a folder; CI builds, tests, packs and smoke-tests it without workflow changes.
- Shared baseline files (`global.json`, `Directory.Build.props`, `.editorconfig`, CI) are copied into each template, because a generated solution must be self-contained. Changes to the baseline are applied to every template in the same pull request.
- All templates share one package version; a breaking change in any template requires a major version.
- The repository can no longer be used as a GitHub template repository; `scripts/rename.sh` is removed.
