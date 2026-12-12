# Template packaging

[Français](../template-packaging.md) | **English**

This repository is both a working solution and the source of the `Yatt.Templates` NuGet package. This page is for maintainers of the template; it does not apply to generated solutions.

## Files involved

| File | Role | Copied into generated solutions |
| --- | --- | --- |
| [`.template.config/template.json`](../../.template.config/template.json) | Template definition for `dotnet new` | No |
| [`pack/Yatt.Templates.csproj`](../../pack/Yatt.Templates.csproj) | Packaging project; produces `Yatt.Templates.<version>.nupkg` | No |
| [`pack/README.md`](../../pack/README.md) | README shown on nuget.org | No |
| [`.github/workflows/template-package.yml`](../../.github/workflows/template-package.yml) | Pack, smoke test and publish | No |
| [`scripts/rename.sh`](../../scripts/rename.sh) | Renaming for repositories created with **Use this template** | No |
| `templates/` (optional) | Additional templates in the same package | No |

## Template definition

| Setting | Value |
| --- | --- |
| `identity` | `Yatt.Templates.CleanArchitecture` |
| `shortName` | `yatt-clean` |
| Name symbol |  `solutionPrefix`, derived from `name`, replaces and renames `Lab.` |
| `preferNameDirectory` | `true`; the output folder is named after the solution |

The `solutionPrefix` symbol applies two transforms to the name given with `-n`/`-o`: characters outside `[A-Za-z0-9_.]` become `_`, then a trailing `.` is appended. Replacing `Lab.` (with the dot) rather than `Lab` avoids altering unrelated words.

Because of this replacement, code and tests must not hard-code the `Lab.` namespace where the generated value matters. Architecture tests compute namespaces from types (for example `typeof(DependencyInjection).Namespace`) for that reason.

The `sources.exclude` list in `template.json` and the `Content Exclude` list in the packaging project must stay in sync. Both exclude build outputs, `.git`, `pack/`, `templates/`, `.template.config/`, `scripts/rename.sh` and `template-package.yml`.

## Package layout

```
Yatt.Templates.<version>.nupkg
└── content/
    ├── yatt-clean/              the repository root
    └── <short-name>/            one folder per entry in templates/
```

To ship another template in the same package (for example `yatt-modulith`), add `templates/yatt-modulith/` with its own `.template.config/template.json` using a distinct `identity` and `shortName`. It is packed automatically.

## Testing locally

```bash
dotnet pack pack/Yatt.Templates.csproj -c Release -o artifacts
dotnet new uninstall Yatt.Templates                  # if a version is already installed
dotnet new install artifacts/Yatt.Templates.1.0.0.nupkg

dotnet new yatt-clean -o /tmp/Contoso.Orders
cd /tmp/Contoso.Orders
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

Check that no `Lab.` identifier remains in the output (`grep -r "Lab\." .`) and that excluded files are absent.

## Continuous integration

The **Package NuGet** workflow runs on pushes to `main` and `develop`, on pull requests, and on `v*.*.*` tags:

1. Packs the template. On a tag, the package version is the tag without `v`; otherwise the `<Version>` from the project is used.
2. Installs the package, generates `SmokeTest`, builds it in Release and runs its unit and architecture tests.
3. Uploads the `.nupkg` as the `nupkg` artifact.
4. On tags only, pushes the package to nuget.org with `--skip-duplicate`, using Trusted Publishing (no stored API key).

## Releasing

Publishing uses nuget.org [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing): GitHub Actions gets a short-lived API key (valid for 1 hour) through OIDC, with no key stored in the repository.

Prerequisites (one-time setup):

- On nuget.org, open your profile menu, **Trusted Publishing**, and add a policy: repository owner `YattuX-Pro`, repository `dotnet-clean-architecture-template`, workflow file `template-package.yml`, environment left empty.
- In GitHub, **Settings > Secrets and variables > Actions**, create the `NUGET_USER` secret with your nuget.org profile name (not your email address).

1. Merge `develop` into `main` through a pull request.
2. Tag the release on `main` with a SemVer version and push the tag:

   ```bash
   git tag v1.1.0
   git push origin v1.1.0
   ```

3. Verify the workflow run and the new version on nuget.org. Users get it with `dotnet new update`.

Use a major version for changes that alter the generated structure in a breaking way, a minor version for new capabilities, and a patch version for fixes and dependency updates.
