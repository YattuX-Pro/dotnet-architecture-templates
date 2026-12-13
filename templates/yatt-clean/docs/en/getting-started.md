# Getting started

[Français](../getting-started.md) | **English**

## Requirements

| Tool | Version | Used for |
| --- | --- | --- |
| .NET SDK | 10.0.100 or later feature band (see [`global.json`](../../global.json)) | Build, run, test |
| Docker | Any recent Docker Engine or Docker Desktop | PostgreSQL for local runs, Testcontainers in integration tests, container image |
| `dotnet-ef` (optional) | 10.x | Creating EF Core migrations: `dotnet tool install --global dotnet-ef` |

## Create a solution

```bash
dotnet new install Yatt.Templates
dotnet new yatt-clean -o Contoso.Orders
```

The value of `-n` (or of `-o` when `-n` is omitted) replaces the `Lab.` prefix in the solution file, project names, folder names and namespaces. Characters other than letters, digits, `_` and `.` are replaced with `_`.

| Command | Purpose |
| --- | --- |
| `dotnet new update` | Update installed templates to their latest published version |
| `dotnet new uninstall Yatt.Templates` | Remove the template package |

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

The API container runs with `ASPNETCORE_ENVIRONMENT=Development`, so the OpenAPI document is exposed and migrations are applied at startup. Compose also provides a demo JWT signing key.

### API on the host, database in Docker

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/Lab.Api   # once
dotnet run --project src/Lab.Api
```

The JWT signing key is in no file of the repository: without it the API refuses to start, and the message shows the command above. See [Authentication](authentication.md#configuration).

The `http` launch profile listens on http://localhost:5080 and uses the connection string from `appsettings.Development.json`, which matches the Compose database.

### Try the endpoints

[`src/Lab.Api/Lab.Api.http`](../../src/Lab.Api/Lab.Api.http) contains requests for every sample scenario: register, login (the token is reused by the following requests), 201, 400, 401, 404, 409, health. It runs in Visual Studio, Rider and VS Code (REST Client).

```bash
curl -X POST http://localhost:5080/auth/register -H "Content-Type: application/json" \
  -d '{ "email": "ada@example.com", "password": "Motdepasse1" }'

TOKEN=$(curl -s -X POST http://localhost:5080/auth/login -H "Content-Type: application/json" \
  -d '{ "email": "ada@example.com", "password": "Motdepasse1" }' | jq -r .accessToken)

curl -i -X POST http://localhost:5080/items -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" -d '{ "title": "First item" }'
```

## First steps on a new solution

1. **Replace the sample aggregate.** `Item` and its `CreateItem` / `GetItem` use cases exist to show every convention end to end. Rename or replace them with your first aggregate, following [Adding a feature](adding-a-feature.md). Remove the matching tests and requests.
2. **Recreate the initial migration.** After replacing `Item`, delete `Lab.Infrastructure/Persistence/Migrations` and recreate `InitialCreate` for your model. See [Persistence › Migrations](persistence.md#migrations).
3. **Review the configuration.** Credentials in `appsettings.Development.json` and `deploy/docker-compose.yml` are for local use only. Provide real connection strings and the `Jwt:SigningKey` through environment variables or a secret store, and adjust `Jwt:Issuer` / `Jwt:Audience`. See [Configuration](configuration.md).
4. **Adjust the README** to describe your service, and record significant design decisions as ADRs in [`docs/adr`](../adr/README.md).
5. **Translate user-facing messages** if needed. Validation and error messages in the sample are written in French; replace them with your product's language.
