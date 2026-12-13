# Contributing

Thank you for considering a contribution. This document describes how changes are proposed and what a pull request must satisfy.

Everyone taking part in the project must follow the [code of conduct](CODE_OF_CONDUCT.md). To report a security vulnerability, do not open an issue: follow [SECURITY.md](SECURITY.md).

## Prerequisites

- .NET SDK 10 (see [`global.json`](global.json))
- Docker, for the integration tests

## Workflow

1. Open an issue for any non-trivial change so the approach can be agreed first.
2. Branch from `develop`: `feat/<topic>`, `fix/<topic>`, `docs/<topic>`, `refactor/<topic>` or `chore/<topic>`.
3. Make the change with tests, and update the documentation when behavior or conventions change: `docs/` for the package, `templates/<short name>/docs/` for a template (French and English).
4. Open a pull request against `develop`. Pull requests are squash-merged.

`main` only receives release merges from `develop`; see [Packaging and releasing › Releasing](docs/en/template-packaging.md#releasing).

## Commit messages

Use [Conventional Commits](https://www.conventionalcommits.org/): `feat: ...`, `fix: ...`, `docs: ...`, `refactor: ...`, `test: ...`, `build: ...`, `ci: ...`, `chore: ...`. The pull request title becomes the squashed commit message, so it must follow the same format.

## Checks

Before requesting a review, run in each template folder you changed (for example `templates/yatt-clean`):

```bash
dotnet format Lab.slnx
dotnet build Lab.slnx -c Release
dotnet test --solution Lab.slnx
```

Changes to a template definition (`.template.config/`), to `pack/` or to a template's file layout or project names must also pass the local packaging check in [Packaging and releasing › Testing locally](docs/en/template-packaging.md#testing-locally).

CI must be green on both workflows: **CI** and **Package NuGet**.

## Guidelines

- Follow the template conventions in [Packaging and releasing](docs/en/template-packaging.md#template-conventions) and each template's own conventions (for example [yatt-clean](templates/yatt-clean/docs/en/conventions.md)); the architecture tests enforce most of them.
- Do not add a package without declaring its version in the template's `Directory.Packages.props`.
- Do not hard-code the `Lab.` prefix in code that must work after template renaming.
- Record significant design decisions as an ADR: in [`docs/adr`](docs/adr/README.md) for the package, in `templates/<short name>/docs/adr` for a template.
- Never commit secrets.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
