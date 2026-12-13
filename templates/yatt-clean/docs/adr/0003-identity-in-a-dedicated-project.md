# ADR-0003: Manage accounts with ASP.NET Core Identity in a dedicated project

- **Status:** Accepted
- **Date:** 2026-12-13

## Context

The API needs authentication: users create an account, sign in, and call protected endpoints with a token. Account management (password hashing, unique emails, lockout) is security-sensitive code that should not be written by hand, and it brings framework types (`IdentityUser`, `UserManager`, an `IdentityDbContext`) that the Application layer must not see.

## Options considered

1. **Identity inside `Lab.Infrastructure`**: one adapter project, one place for EF Core. Mixes two concerns with different lifecycles (business data and accounts) in one project and one `DbContext`, and makes it harder to remove Identity later.
2. **Identity in its own project, `Lab.Identity`**: a second adapter next to Infrastructure, with its own `IdentityDbContext`, schema and migrations; Application declares `IIdentityService`, `ITokenService` and `ICurrentUser`; Api only validates tokens.
3. **External identity provider** (Keycloak, Entra ID, Auth0): no password storage at all; the API only validates tokens issued by the provider. Requires running or subscribing to a provider, which is heavy for a template meant to run with `docker compose up`.

## Decision

Option 2. `Lab.Identity` references Application only. `AppIdentityDbContext` lives in the `identity` PostgreSQL schema with its own migrations history table. Tokens are HMAC-SHA256 JWTs signed with `Jwt:SigningKey`, which is never committed in `appsettings*.json` and is validated at startup. Option 3 stays open: removing `Lab.Identity` and pointing `AddJwtBearer` at a provider's authority changes neither Application nor Infrastructure.

## Consequences

- Use cases (`Register`, `Login`, `GetCurrentUser`) go through the mediator and the pipeline like any other feature, and are unit tested with fakes.
- `LayerDependencyTests` enforces that Application references neither `Lab.Identity` nor ASP.NET Core Identity, and that Identity references neither Infrastructure, Api nor Domain.
- Two `DbContext` types share one database: `EnsureCreated` no longer works, so both contexts use EF Core migrations, and `dotnet ef` commands need `--context`.
- Accounts are not domain entities: a business rule that needs the user stores its id (from `ICurrentUser`), never an `ApplicationUser`.
- Refresh tokens, email confirmation and password reset are not included; they can be added inside `Lab.Identity`.
