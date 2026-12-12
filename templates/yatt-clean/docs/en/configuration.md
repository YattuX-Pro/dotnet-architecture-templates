# Configuration

[Français](../configuration.md) | **English**

## Application settings

The API uses the standard ASP.NET Core configuration stack: `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development), environment variables, then command-line arguments.

| Key | Required | Default source | Description |
| --- | --- | --- | --- |
| `ConnectionStrings:Database` | Yes | `appsettings.Development.json` (local only) | Npgsql connection string. Startup fails with `InvalidOperationException` if missing. |
| `Logging:LogLevel:*` | No | `appsettings.json` | `Information` by default, `Warning` for `Microsoft.AspNetCore` |
| `AllowedHosts` | No | `appsettings.json` | `*` |
| `ASPNETCORE_ENVIRONMENT` | No | Launch profile / Compose | `Development` enables OpenAPI and schema creation |

Environment variables use `__` as the section separator:

```bash
export ConnectionStrings__Database="Host=db.internal;Port=5432;Database=orders;Username=orders;Password=..."
```

The credentials committed in `appsettings.Development.json` and `deploy/docker-compose.yml` (`lab`/`lab`) target a local container only. Never commit real credentials; use environment variables, user secrets (`dotnet user-secrets`) or your platform's secret store.

## Environment-specific behavior

| Behavior | Development | Other environments |
| --- | --- | --- |
| OpenAPI document at `/openapi/v1.json` | Enabled | Disabled |
| Schema creation (`EnsureCreated`) at startup | Enabled | Disabled |
| `/health` | Enabled | Enabled |
| Exception handling and ProblemDetails | Same | Same |

## Ports

| Context | URL |
| --- | --- |
| `dotnet run` (`http` launch profile) | http://localhost:5080 |
| Container (`ASPNETCORE_HTTP_PORTS` default) | 8080 |
| PostgreSQL in Compose | localhost:5432 |

## Docker

### Image

[`src/Lab.Api/Dockerfile`](../../src/Lab.Api/Dockerfile) is a multi-stage build: the `sdk:10.0` stage publishes in Release, the final `aspnet:10.0` stage contains only the published output and runs as the non-root `$APP_UID` user on port 8080. Build from the repository root:

```bash
docker build -f src/Lab.Api/Dockerfile -t lab-api .
```

[`.dockerignore`](../../.dockerignore) keeps build outputs and local files out of the build context.

### Compose

[`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) defines:

| Service | Image | Notes |
| --- | --- | --- |
| `db` | `postgres:17-alpine` | Database `lab`, user `lab`; data in the `db-data` volume; `pg_isready` health check |
| `api` | Built from the Dockerfile | Waits for `db` to be healthy; `Development` environment; port 8080 |

```bash
docker compose -f deploy/docker-compose.yml up --build      # API + database
docker compose -f deploy/docker-compose.yml up -d db        # database only
docker compose -f deploy/docker-compose.yml down -v         # stop and delete data
```

## Build settings

[`Directory.Build.props`](../../Directory.Build.props) applies to every project:

| Property | Value |
| --- | --- |
| `TargetFramework` | `net10.0` |
| `LangVersion` | `latest` |
| `Nullable` | `enable` |
| `ImplicitUsings` | `enable` |
| `TreatWarningsAsErrors` | `true` |
| `AnalysisLevel` | `latest` |
| `Deterministic` | `true` |
| `InvariantGlobalization` | `true` |

[`.editorconfig`](../../.editorconfig) defines formatting and analyzer severities. Because warnings are errors, analyzer findings fail the build locally and on CI.

## Package management

Versions are managed centrally in [`Directory.Packages.props`](../../Directory.Packages.props) ([Central Package Management](https://learn.microsoft.com/nuget/consume-packages/central-package-management)). Project files reference packages without a version:

```xml
<PackageReference Include="FluentValidation" />
```

To add a package, declare its `PackageVersion` in the matching group of `Directory.Packages.props`, then reference it from the project. [Dependabot](../../.github/dependabot.yml) proposes grouped NuGet updates weekly and GitHub Actions updates monthly.

## SDK

[`global.json`](../../global.json) pins the SDK to `10.0.100` with `rollForward: latestFeature`, and selects Microsoft.Testing.Platform as the `dotnet test` runner.
