# Getting started

[Français](../getting-started.md) | **English**

## Prerequisites

| Tool | Version | Used for |
| --- | --- | --- |
| .NET SDK | 10.0.100 or a later feature band (see [`global.json`](../../global.json)) | Build, run, test |
| Docker | Any recent Docker Engine or Docker Desktop | Local PostgreSQL, Testcontainers in integration tests, container image |
| `dotnet-ef` | 10.x | Creating EF Core migrations: `dotnet tool install --global dotnet-ef` |

## Create a solution

```bash
dotnet new install Yatt.Templates
dotnet new yatt-modulith -o Contoso.Orders
```

The value of `-n` (or of `-o` when `-n` is omitted) replaces the `Lab.` prefix in the solution file, project names, folder names and namespaces. Characters other than letters, digits, `_` and `.` are replaced with `_`.

## Run locally

### Everything in containers

```bash
docker compose -f deploy/docker-compose.yml up --build
```

| Endpoint | URL |
| --- | --- |
| API | http://localhost:8080 |
| OpenAPI document | http://localhost:8080/openapi/v1.json |
| Health probes | http://localhost:8080/health/live, http://localhost:8080/health/ready |
| OpenTelemetry dashboard (traces, metrics, logs) | http://localhost:18888 |

### API on your machine, database in Docker

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Lab.Api
```

The `http` launch profile listens on http://localhost:5080 and uses the connection string in `appsettings.Development.json`, which matches the Compose database. Each module's migrations are applied at startup.

### Try the endpoints

Reads are public. Writes need a token carrying the module's scope: `catalog:write` to create an item, `orders:write` to place an order. Locally, `dotnet user-jwts` creates one (see [Security](security.md#locally-dotnet-user-jwts)):

```bash
dotnet user-jwts create --project src/Lab.Api --scope catalog:write --scope orders:write    # prints the token

curl -i -X POST http://localhost:5080/catalog/items \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{ "title": "First item" }'

curl -i "http://localhost:5080/catalog/items?page=1&pageSize=20"
```

[`src/Lab.Api/Lab.Api.http`](../../src/Lab.Api/Lab.Api.http) chains the sample scenarios: create an item, order it, watch its ordered quantity grow (through the `OrderPlacedIntegrationEvent` event), then the error cases (400, 401, 404, 409). Paste the token into its `@token` variable.

## First steps on a new solution

1. **Replace the sample.** The `Catalog` and `Orders` modules show every convention end to end, including a call from one module to another. Rename or replace them with your own modules following [Adding a feature](adding-a-feature.md), then delete the matching tests and requests.
2. **Start from fresh initial migrations.** Once your models are in place, delete each module's `Persistence/Migrations` folder and generate its own `InitialCreate`. See [Persistence › Migrations](persistence.md#migrations).
3. **Plug in your identity provider.** Fill in `Authentication:Schemes:Bearer` (authority, audience) and rename the scopes in each module's `<Name>Permissions` class. See [Security](security.md).
4. **Review configuration.** The credentials in `appsettings.Development.json` and `deploy/docker-compose.yml` are for local use only; adjust the rate limit, CORS origins and outbox settings. See [Configuration](configuration.md).
5. **Send telemetry** to your tool with `OTEL_EXPORTER_OTLP_ENDPOINT`. See [Observability](observability.md).
6. **Rewrite the README** to describe your service, and record significant decisions as ADRs in [`docs/adr`](../adr/README.md).
7. **Adapt user-facing messages.** The sample validation and error messages are in French.
