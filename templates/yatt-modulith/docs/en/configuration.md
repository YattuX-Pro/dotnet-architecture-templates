# Configuration

[Français](../configuration.md) | **English**

## Application settings

The API uses the standard ASP.NET Core configuration stack: `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development), environment variables, then command-line arguments.

| Key | Required | Default source | Description |
| --- | --- | --- | --- |
| `ConnectionStrings:Database` | Yes | `appsettings.Development.json` (local only) | Npgsql connection string. Startup fails with `InvalidOperationException` if missing. |
| `Logging:LogLevel:*` | No | `appsettings.json` | `Information` by default, `Warning` for `Microsoft.AspNetCore` |
| `Logging:Console:FormatterName` | No | `appsettings.json` / `.Development.json` | `json` (one JSON line per log); `simple` in Development |
| `AllowedHosts` | No | `appsettings.json` | `*` |
| `Authentication:Schemes:Bearer:Authority` | In production | Environment variables | Identity provider that issues tokens. See [Security](security.md) |
| `Authentication:Schemes:Bearer:ValidIssuer` | Yes | `appsettings.Development.json` (`dotnet-user-jwts`) | Expected token issuer |
| `Authentication:Schemes:Bearer:ValidAudiences` | Yes | `appsettings.Development.json` (`http://localhost:5080`) | Accepted audiences |
| `Authentication:Claims:UserId` | Yes | `appsettings.json` (`sub`) | Token claim holding the user's stable identifier. See [Switching authentication servers](security.md#switching-authentication-servers) |
| `Authentication:Claims:Permissions` | Yes | `appsettings.json` (`scope`, `scp`) | Token claims that grant permissions (list, JSON array or `claim.property` path). Validated at startup |
| `Cors:AllowedOrigins` | No | `appsettings.json` (empty) / `.Development.json` | Allowed browser origins |
| `RateLimiting:PermitLimit` | No | `appsettings.json` (`100`) | Requests per client per window, between 1 and 100,000 |
| `RateLimiting:WindowSeconds` | No | `appsettings.json` (`60`) | Window length, between 1 and 3,600 |
| `Outbox:Enabled` | No | `true` | `false` stops delivery of events between modules. See [Integration events](integration-events.md#settings) |
| `Outbox:PollingIntervalMilliseconds` | No | `appsettings.json` (`1000`) | Outbox read interval, between 50 and 60,000 |
| `Outbox:BatchSize` | No | `appsettings.json` (`20`) | Messages read per pass, between 1 and 1,000 |
| `Outbox:MaxAttempts` | No | `appsettings.json` (`5`) | Attempts before a message is abandoned, between 1 and 100 |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | No | Environment variables | Enables OpenTelemetry export. See [Observability](observability.md) |
| `OTEL_SERVICE_NAME` | No | Environment variables | Service name in the observability tool |
| `ASPNETCORE_ENVIRONMENT` | No | Launch profile / Compose | `Development` enables OpenAPI and applying migrations at startup |

Typed options (`RateLimiting`, `Outbox`) are validated **at startup** (`ValidateDataAnnotations().ValidateOnStart()`): an invalid value stops the application with a clear message instead of failing on the first call.

Environment variables use `__` as the section separator:

```bash
export ConnectionStrings__Database="Host=db.internal;Port=5432;Database=orders;Username=orders;Password=..."
```

The credentials committed in `appsettings.Development.json` and `deploy/docker-compose.yml` (`lab`/`lab`) target a local container only. Never commit real credentials; use environment variables, user secrets (`dotnet user-secrets`) or your platform's secret store.

## Environment-specific behavior

| Behavior | Development | Other environments |
| --- | --- | --- |
| OpenAPI document at `/openapi/v1.json` | Enabled | Disabled |
| Applying each module's migrations at startup | Enabled | Disabled (deployment pipeline step) |
| Console log format | `simple` | `json` |
| `/health/live`, `/health/ready` | Enabled | Enabled |
| Authentication, authorization, rate limiting, outbox | Same | Same |
| Exception handling and ProblemDetails | Same | Same |

## Ports

| Context | URL |
| --- | --- |
| `dotnet run` (`http` launch profile) | http://localhost:5080 |
| Container (`ASPNETCORE_HTTP_PORTS` default) | 8080 |
| PostgreSQL in Compose | localhost:5432 |
| OpenTelemetry dashboard in Compose | http://localhost:18888 (UI), localhost:4317 (OTLP intake) |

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
| `dashboard` | `mcr.microsoft.com/dotnet/aspire-dashboard` | Receives and displays traces, metrics and logs; port 18888 |
| `api` | Built from the Dockerfile | Waits for `db` to be healthy; `Development` environment; exports telemetry to `dashboard`; reads your user secrets to accept `dotnet user-jwts` tokens; port 8080 |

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

To add a package, declare its `PackageVersion` in the matching group of `Directory.Packages.props`, then reference it from the project.

`CentralPackageTransitivePinningEnabled` is on: a version declared in `Directory.Packages.props` also wins when the package only arrives as a dependency of another one. This is how a vulnerability in a transitive dependency gets fixed without waiting for the library that brings it. Example in the file: `Microsoft.Bcl.Cryptography`, brought in at a vulnerable version by the JWT stack and pinned to a fixed version. Because NuGet security warnings (`NU1903`) are errors, a vulnerable dependency fails the build. [Dependabot](../../.github/dependabot.yml) proposes grouped NuGet updates weekly and GitHub Actions updates monthly.

## SDK

[`global.json`](../../global.json) pins the SDK to `10.0.100` with `rollForward: latestFeature`, and selects Microsoft.Testing.Platform as the `dotnet test` runner.
