# Packaging and releasing

[Français](../template-packaging.md) | **English**

This repository is the source of the `Yatt.Templates` NuGet package, which contains several `dotnet new` templates. This page is for maintainers; it does not apply to generated solutions.

## Files involved

| File | Purpose |
| --- | --- |
| `templates/<short name>/` | One template: a complete solution with its documentation and CI, copied as-is into generated solutions |
| `templates/<short name>/.template.config/template.json` | Template definition for `dotnet new` (not copied) |
| [`pack/Yatt.Templates.csproj`](../../pack/Yatt.Templates.csproj) | Packaging project; produces `Yatt.Templates.<version>.nupkg` with every template |
| [`pack/README.md`](../../pack/README.md) | README shown on nuget.org |
| [`.github/workflows/ci.yml`](../../.github/workflows/ci.yml) | Build and test the sources of every template |
| [`.github/workflows/template-package.yml`](../../.github/workflows/template-package.yml) | Packing, smoke test of every template and publishing |

## Package content

```
Yatt.Templates.<version>.nupkg
└── content/
    ├── yatt-clean/          templates/yatt-clean/
    └── <short name>/        one folder per entry of templates/
```

The packaging project packs everything under `templates/` except build outputs (`bin/`, `obj/`, `TestResults/`) and IDE files.

## Template conventions

Every `templates/<short name>/` folder follows the same rules, which the workflows rely on:

| Rule | Reason |
| --- | --- |
| The folder name is the template `shortName`, prefixed with `yatt-` | A readable, consistent short name in `dotnet new list yatt` |
| A unique `identity` of the form `Yatt.Templates.<Style>` | `dotnet new` identifies templates by their `identity` |
| A `Lab.slnx` solution at the root and projects prefixed with `Lab.` | The `solutionPrefix` symbol replaces `Lab.` with the chosen name; CI builds `Lab.slnx` |
| Its own `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.gitignore` | A generated solution must be self-contained |
| Its own CI in `.github/workflows/ci.yml` and `.github/dependabot.yml` | Shipped in the generated solution; GitHub does not run workflows outside the repository root |
| Dockerfiles under `src/` | Repository CI builds every Dockerfile found under `src/` |
| French (default) and English documentation in `README.md`, `README.en.md` and `docs/` | Shipped in the generated solution |

The `solutionPrefix` symbol applies two transforms to the name given with `-n`/`-o`: characters outside `[A-Za-z0-9_.]` become `_`, then a `.` is appended. Replacing `Lab.` (with the dot) rather than `Lab` avoids touching unrelated words. Code and tests must therefore not hard-code the `Lab.` namespace where the generated value matters: the architecture tests derive namespaces from types.

## Adding a template

1. Create `templates/yatt-<style>/` with a `Lab.slnx` solution that builds and whose tests pass.
2. Copy `.template.config/template.json` from an existing template, then change `identity`, `groupIdentity`, `name`, `shortName`, `description` and `classifications`.
3. Add a row to the template table in [`README.md`](../../README.md), [`README.en.md`](../../README.en.md) and [`pack/README.md`](../../pack/README.md).
4. Describe when to choose the template, its trade-offs and how to move to or from the others in [Choosing an architecture](choosing-an-architecture.md) and its French version, and link the guide from the template README.

Both workflows and Dependabot pick up the new folder with no other change.

## Testing locally

```bash
dotnet pack pack/Yatt.Templates.csproj -c Release -o artifacts
dotnet new uninstall Yatt.Templates                  # if a version is already installed
dotnet new install artifacts/Yatt.Templates.1.0.0.nupkg
dotnet new list yatt

dotnet new yatt-clean -o /tmp/Contoso.Orders
cd /tmp/Contoso.Orders
grep -rIl "Lab\." .                                  # must print nothing
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

## Continuous integration

The **CI** workflow builds and tests every folder under `templates/` as it is in the repository, then builds its Docker images.

The **Package NuGet** workflow runs on pushes to `main` and `develop`, on pull requests and on `v*.*.*` tags:

1. Packs every template. On a tag, the package version is the tag without the `v`; otherwise it is the project `<Version>`.
2. For each template: installs the package, generates `SmokeTest`, checks that no `Lab.` reference is left, builds in Release and runs all tests.
3. Uploads the `.nupkg` as the `nupkg` artifact.
4. On tags only, and when every smoke test passes, pushes the package to nuget.org with `--skip-duplicate`, using Trusted Publishing (no stored API key).

## Releasing

Publishing uses nuget.org [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing): GitHub Actions gets a short-lived API key (valid for 1 hour) through OIDC, with no key stored in the repository.

One-time setup:

- On nuget.org, profile menu, **Trusted Publishing**, add a policy: repository owner `YattuX-Pro`, repository `dotnet-architecture-templates`, workflow file `template-package.yml`, environment empty.
- In GitHub, **Settings > Secrets and variables > Actions**, create the `NUGET_USER` secret with your nuget.org profile name (not your email address).

1. Merge `develop` into `main` through a pull request.
2. Tag the version on `main` with a SemVer number and push the tag:

   ```bash
   git tag v1.1.0
   git push origin v1.1.0
   ```

3. Check the workflow run and the new version on nuget.org. Users pick it up with `dotnet new update`.

All templates share the package version. Use a major version when a template changes its generated structure in a breaking way or a template is removed, a minor version for a new template or capability, and a patch version for fixes and dependency updates.
