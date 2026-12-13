# Getting started

[Français](../getting-started.md) | **English**

## Prerequisites

| Tool | Version | Used for |
| --- | --- | --- |
| .NET SDK | 10.0.100 or a later feature band (see [`global.json`](../../global.json)) | Build, run, test |
| Docker | Any recent Docker Engine or Docker Desktop | Local PostgreSQL, Testcontainers in integration tests, container image |
| `dotnet-ef` (optional) | 10.x | Creating EF Core migrations: `dotnet tool install --global dotnet-ef` |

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
| Health check | http://localhost:8080/health |

### API on your machine, database in Docker

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Lab.Api
```

The `http` launch profile listens on http://localhost:5080 and uses the connection string in `appsettings.Development.json`, which matches the Compose database.

### Try the endpoints

[`src/Lab.Api/Lab.Api.http`](../../src/Lab.Api/Lab.Api.http) chains the sample scenarios: create an item, order it, then the error cases (400, 404).

```bash
curl -i -X POST http://localhost:5080/catalog/items \
  -H "Content-Type: application/json" \
  -d '{ "title": "First item" }'
```

## First steps on a new solution

1. **Replace the sample.** The `Catalog` and `Orders` modules show every convention end to end, including a call from one module to another. Rename or replace them with your own modules following [Adding a feature](adding-a-feature.md), then delete the matching tests and requests.
2. **Switch to migrations.** In Development the tables of each module are created at startup. Once your model is in place, add the first migration of each module and remove the call to `InitializeModuleDatabasesAsync` from `Program.cs`. See [Persistence › Migrations](persistence.md#migrations).
3. **Review configuration.** The credentials in `appsettings.Development.json` and `deploy/docker-compose.yml` are for local use only. See [Configuration](configuration.md).
4. **Rewrite the README** to describe your service, and record significant decisions as ADRs in [`docs/adr`](../adr/README.md).
5. **Adapt user-facing messages.** The sample validation and error messages are in French.
