# Authentication

[Français](../authentication.md) | **English**

The API authenticates callers with **JWTs it issues itself**. Accounts (email, password hash, lockout) are managed by **ASP.NET Core Identity** in a dedicated project: `Lab.Identity`.

## Who does what

| Project | Role | What it does not know |
| --- | --- | --- |
| `Lab.Application` | Declares the `IIdentityService`, `ITokenService` and `ICurrentUser` ports and the `Register`, `Login`, `GetCurrentUser` use cases | ASP.NET Core Identity, JWTs, HTTP |
| `Lab.Identity` | Implements `IIdentityService` (Identity's UserManager) and `ITokenService` (HMAC-SHA256 signed JWT); owns `AppIdentityDbContext` and its migrations | Api, Infrastructure, Domain |
| `Lab.Api` | Validates incoming tokens (`AddJwtBearer`), exposes `/auth/*`, implements `ICurrentUser` from `HttpContext` | How a token is made |

```mermaid
flowchart LR
    Api["Lab.Api<br/>AddJwtBearer, /auth/*, CurrentUser"] --> Identity
    Api --> Infrastructure
    Api --> Application
    Identity["Lab.Identity<br/>UserManager, AppIdentityDbContext,<br/>JwtTokenService"] --> Application
    Infrastructure["Lab.Infrastructure"] --> Application
    Application["Lab.Application<br/>IIdentityService, ITokenService, ICurrentUser"] --> Domain["Lab.Domain"]
```

`Lab.Identity` and `Lab.Infrastructure` are sibling adapters: neither references the other, and `LayerDependencyTests` checks it. Replacing Identity with an external provider (Keycloak, Entra ID…) would touch neither Application nor Infrastructure.

## Endpoints

| Method and route | Access | Body | Responses |
| --- | --- | --- | --- |
| `POST /auth/register` | Anonymous | `{ "email", "password" }` | 201 `{ id, email }` · 400 (invalid field or weak password) · 409 (email already used) |
| `POST /auth/login` | Anonymous | `{ "email", "password" }` | 200 `{ accessToken, tokenType: "Bearer", expiresAt }` · 401 |
| `GET /auth/me` | Token required | — | 200 `{ id, email, roles }` · 401 |
| `POST /items` | Token required | `{ "title" }` | 201 · 400 · 401 · 409 |
| `GET /items/{id}` | Anonymous | — | 200 · 404 |

The client sends the token with every protected request:

```http
GET /auth/me
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

Every error, 401 included, is a `ProblemDetails`: a 401 from the middleware (missing or invalid token) gets its body from `UseStatusCodePages`; a 401 thrown by a handler (`UnauthorizedException`) goes through `UnauthorizedExceptionHandler`.

## Login flow

```mermaid
sequenceDiagram
    participant C as Client
    participant E as AuthEndpoints
    participant H as LoginCommandHandler
    participant I as IdentityService
    participant T as JwtTokenService
    C->>E: POST /auth/login { email, password }
    E->>H: sender.SendAsync(LoginCommand)
    H->>I: CheckCredentialsAsync(email, password)
    I-->>H: AuthenticatedUser, or null (wrong / locked out)
    alt null
        H-->>C: UnauthorizedException → 401
    else user
        H->>T: CreateAccessToken(user)
        T-->>H: AccessToken (JWT, expiresAt)
        H-->>C: 200 { accessToken, tokenType, expiresAt }
    end
```

Then, on each protected request, `UseAuthentication` reads the `Authorization` header, validates the token and fills `HttpContext.User`. `UseAuthorization` rejects (401) routes marked `RequireAuthorization()` when the user is not authenticated. A handler that needs to know the caller injects `ICurrentUser`.

## The token

| Claim | Content |
| --- | --- |
| `sub` | User id (read by `CurrentUser.UserId`) |
| `email` | Email (used as `User.Identity.Name`) |
| `role` | One per role, absent when the user has none |
| `jti` | Unique token id |
| `iss`, `aud` | Issuer and audience, compared to `Jwt:Issuer` and `Jwt:Audience` |
| `iat`, `nbf`, `exp` | Issued-at, not-before and expiry |

A JWT is **signed, not encrypted**: anyone can read it. Never put secrets in it.

The API rejects a token if any check fails ([`ConfigureJwtBearerOptions`](../../src/Lab.Api/Security/ConfigureJwtBearerOptions.cs)): signature, algorithm (`HS256` only), issuer, audience, expiry (30 seconds of clock skew).

## Configuration

| Key | Default | Description |
| --- | --- | --- |
| `Jwt:Issuer` | `lab-api` (`appsettings.json`) | Token issuer |
| `Jwt:Audience` | `lab-api` (`appsettings.json`) | Token audience |
| `Jwt:AccessTokenLifetime` | `00:15:00` | Token lifetime |
| `Jwt:SigningKey` | **none** | HMAC secret key, at least 32 bytes |

`Jwt:SigningKey` is in no `appsettings*.json` file. Startup fails with an explicit message when it is missing or too short (`JwtOptionsValidator`, `ValidateOnStart`).

```bash
# Locally (once per machine): dotnet's secret store, outside the repository
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/Lab.Api

# Elsewhere: environment variable or the platform's secret store
export Jwt__SigningKey="..."
```

`deploy/docker-compose.yml` provides a demo key so `docker compose up` works without setup; never use it anywhere else.

Whoever knows the key can mint a token for any user. Rotating it invalidates every outstanding token.

## Account rules

Set in [`Lab.Identity/DependencyInjection.cs`](../../src/Lab.Identity/DependencyInjection.cs):

| Rule | Value |
| --- | --- |
| Password | At least 8 characters, one digit, one lowercase and one uppercase letter |
| Email | Unique, case-insensitive; also used as the user name |
| Lockout | 15 minutes after 5 consecutive wrong passwords |

Identity messages returned to clients are translated by `FrenchIdentityErrorDescriber`. Login always answers the same 401 with the same message, whether the email is unknown, the password wrong or the account locked: attackers cannot probe for accounts.

## Database

`AppIdentityDbContext` uses the same database as `AppDbContext`, in the `identity` PostgreSQL schema, with its own `identity.__EFMigrationsHistory` table. Each context has its own migrations:

| Context | Project | Migrations folder |
| --- | --- | --- |
| `AppDbContext` | `Lab.Infrastructure` | `Persistence/Migrations` |
| `AppIdentityDbContext` | `Lab.Identity` | `Persistence/Migrations` |

```bash
dotnet ef migrations add AddDisplayName \
  --project src/Lab.Identity --startup-project src/Lab.Api \
  --context AppIdentityDbContext --output-dir Persistence/Migrations
```

In Development, `Program.cs` applies both contexts' migrations at startup. See [Persistence › Migrations](persistence.md#migrations) for production.

## Protecting an endpoint

```csharp
group.MapDelete("/{id:guid}", ...).RequireAuthorization();
```

To know the caller in a handler, inject `ICurrentUser`:

```csharp
public sealed class ArchiveItemCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser) ...
    var userId = currentUser.UserId ?? throw new UnauthorizedException("Authentication required.");
```

To restrict a route to a role: `.RequireAuthorization(policy => policy.RequireRole("admin"))`. Create roles with `RoleManager<IdentityRole<Guid>>` and assign them with `UserManager.AddToRoleAsync` (no admin endpoint is provided).

## Tests

| Suite | What is checked |
| --- | --- |
| Unit | `Register`, `Login`, `GetCurrentUser` handlers with fakes (`FakeIdentityService`, `FakeTokenService`, `FakeCurrentUser`); the password never appears in `ToString()` |
| Architecture | Application references neither `Lab.Identity` nor ASP.NET Core Identity; Identity references neither Infrastructure, Api nor Domain; Identity folder conventions |
| Integration | Full flow against PostgreSQL: register, duplicate, weak password, login, token contents, lockout, `/auth/me`, forged tokens (other key, expired, other issuer, other audience), both contexts' migrations |

`ApiFactory.CreateAuthenticatedClientAsync` registers and logs in through the real endpoints: integration tests have no authentication shortcut.

## Going further

- **Refresh tokens**: a long-lived, server-side, revocable token to get a new access token without the password.
- **Email confirmation and password reset**: `AddDefaultTokenProviders()` and an email sender.
- **Rate limiting** on `/auth/login`, on top of per-account lockout.
- **External identity provider** (Keycloak, Entra ID, Auth0): delete `Lab.Identity`, configure `AddJwtBearer` with the provider's `Authority`, keep `ICurrentUser`. See [ADR 0003](../adr/0003-identity-in-a-dedicated-project.md).
