# Security

[Français](../security.md) | **English**

The API applies three protections by default: **JWT bearer authentication**, **permission-based authorization** on writes, and **rate limiting**. CORS is closed except for listed origins. The code is the same in every environment: only configuration changes.

## Authentication: JWT bearer tokens

[`SecurityExtensions.AddSecurity`](../../src/Lab.Api/Security/SecurityExtensions.cs) registers the `Bearer` scheme with `AddJwtBearer()`. The API does not issue tokens: it **validates** tokens issued by an identity provider (Entra ID, Auth0, Keycloak, Cognito...). For each request it checks the signature, the issuer (`iss`), the audience (`aud`) and the expiry.

Settings come from the `Authentication:Schemes:Bearer` section:

| Key | Production example | Purpose |
| --- | --- | --- |
| `Authority` | `https://login.microsoftonline.com/<tenant>/v2.0` | Provider address. The API downloads the public signing keys from it (OpenID Connect discovery). |
| `ValidIssuer` | usually the same as `Authority` | Expected `iss` value |
| `ValidAudiences` | `[ "api://contoso-orders" ]` | Accepted `aud` values: this API's identifier at the provider |

```bash
export Authentication__Schemes__Bearer__Authority="https://login.microsoftonline.com/<tenant>/v2.0"
export Authentication__Schemes__Bearer__ValidAudiences__0="api://contoso-orders"
```

`MapInboundClaims = false` keeps the token's claim names (`sub`, `scope`) as they are, instead of mapping them to Microsoft URIs.

### Locally: `dotnet user-jwts`

The .NET SDK ships a development token issuer. `appsettings.Development.json` already contains the issuer (`dotnet-user-jwts`) and audience (`http://localhost:5080`) it uses.

```bash
dotnet user-jwts create --project src/Lab.Api --scope catalog:write --scope orders:write
```

The command prints a token and stores its signing key in the project's user secrets (never in the repository). Paste the token into the `@token` variable of [`Lab.Api.http`](../../src/Lab.Api/Lab.Api.http), or:

```bash
curl -X POST http://localhost:5080/catalog/items \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{ "title": "First item" }'
```

With Docker Compose, the containerized API reads the same user secrets, mounted read-only from `~/.microsoft/usersecrets` (on Windows, set `USER_SECRETS_DIR=%APPDATA%\Microsoft\UserSecrets`). This mount and the container's `root` user are for the local demo only.

## Authorization: one permission per action, declared by each module

Being authenticated is not enough to write: the token must grant the permission of the module involved (through a scope, a role... depending on the provider, see [Switching authentication servers](#switching-authentication-servers)). Each module declares its own permissions in its `Add<Name>Module()` method, with `AddPermissionPolicies` ([`PermissionPolicies`](../../src/Lab.Shared/Security/PermissionPolicies.cs)). The host does not know them: adding a module does not require changing `Program.cs` for its permissions.

| Module | Policy (= required permission) | Constant | Used by |
| --- | --- | --- | --- |
| Catalog | `catalog:write` | [`CatalogPermissions.Write`](../../src/Modules/Catalog/Lab.Modules.Catalog/CatalogPermissions.cs) | `POST /catalog/items` |
| Orders | `orders:write` | [`OrdersPermissions.Write`](../../src/Modules/Orders/Lab.Modules.Orders/OrdersPermissions.cs) | `POST /orders` |

```csharp
// In CatalogModule.AddCatalogModule
services.AddPermissionPolicies(CatalogPermissions.Write);

// In the slice
app.MapPost("/catalog/items", ...)
    .RequireAuthorization(CatalogPermissions.Write);
```

A permission on one module grants nothing on another: a `catalog:write` token gets 403 on `POST /orders`.

| Situation | Response |
| --- | --- |
| No token, expired or badly signed token | 401 ProblemDetails |
| Valid token without the permission | 403 ProblemDetails |
| Valid token with the permission | The slice runs |

Reads (`GET`) are public in the sample. To protect the whole API, add a `FallbackPolicy` in `AddSecurity` ([`src/Lab.Api/Security`](../../src/Lab.Api/Security/SecurityExtensions.cs)):

```csharp
services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
```

**Safety net:** [`EndpointSecurityConventionTests`](../../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) reads every registered route and fails if a `POST`, `PUT`, `PATCH` or `DELETE` endpoint requires no authorization. Forgetting `RequireAuthorization` on a new slice, in any module, fails CI.

## Switching authentication servers

All security lives in one place: [`src/Lab.Api/Security`](../../src/Lab.Api/Security). Modules only see the contract in [`Lab.Shared/Security`](../../src/Lab.Shared/Security): `ICurrentUser`, `AddPermissionPolicies` and their permission names. They never read a token, a claim or `HttpContext.User`: [`SecurityConventionTests`](../../tests/Lab.ArchitectureTests/Conventions/SecurityConventionTests.cs) fails the build otherwise.

The code knows no provider in particular. Keycloak, Microsoft Entra ID, Auth0, Okta or any OpenID Connect server plugs in through **configuration**:

```
token ──► AddJwtBearer ──────────────► ClaimsMappingTransformation ──► application claims ──────► policies, ICurrentUser,
          signature, iss, aud, exp     reads Authentication:Claims      app:user_id, app:permission    rate limiting
          (Authentication:Schemes:Bearer)
```

| File in `Security` | Purpose |
| --- | --- |
| `SecurityExtensions.cs` | Wires everything: JWT, claims mapping, current user, CORS |
| `ClaimsMappingOptions.cs` | The `Authentication:Claims` section, validated at startup |
| `ClaimsMappingTransformation.cs` | Maps provider claims to `app:user_id` and `app:permission` claims |
| `HttpCurrentUser.cs` | Implements `ICurrentUser` from those claims |

### Configuration

```json
"Authentication": {
  "Schemes": {
    "Bearer": { "Authority": "https://<server>", "ValidAudiences": [ "<API identifier>" ] }
  },
  "Claims": {
    "UserId": "sub",
    "Permissions": [ "scope", "scp" ]
  }
}
```

`Permissions` lists the claims that grant permissions. They are read in order and combined, in any of these shapes:

| Shape in the token | Example | Configuration |
| --- | --- | --- |
| Space-separated list | `"scope": "catalog:write profile"` | `"scope"` |
| JSON array (or several claims with the same name) | `"permissions": ["catalog:write"]` | `"permissions"` |
| Path inside a JSON claim | `"realm_access": { "roles": ["catalog:write"] }` | `"realm_access.roles"` |
| Claim name containing dots | `"https://contoso.com/roles": ["catalog:write"]` | `"https://contoso.com/roles"` |

An `app:…` claim carried by the token itself is ignored: only the claims computed by the mapping count.

### Provider examples

| Provider | `Authority` | `UserId` | `Permissions` | Note |
| --- | --- | --- | --- | --- |
| Keycloak | `https://<host>/realms/<realm>` | `sub` | `["scope"]` (client scopes), `["realm_access.roles"]` (realm roles) or `["resource_access.<client>.roles"]` (client roles) | Add an audience mapper to the client: without it, the token audience is `account` |
| Microsoft Entra ID | `https://login.microsoftonline.com/<tenant>/v2.0` | `oid` | `["scp", "roles"]` | `scp`: delegated permissions (a user); `roles`: app roles (a service) |
| Auth0 | `https://<tenant>.auth0.com/` | `sub` | `["permissions"]` or `["scope"]` | Enable RBAC and "Add Permissions in the Access Token" on the API |
| Okta | `https://<domain>/oauth2/default` | `uid` | `["scp"]` | `sub` holds the login (often the email), `uid` the stable identifier |

These values are starting points: check them against your provider's documentation and by decoding a test token. With environment variables, for Keycloak for example:

```bash
export Authentication__Schemes__Bearer__Authority="https://auth.contoso.com/realms/contoso"
export Authentication__Schemes__Bearer__ValidAudiences__0="lab-api"
export Authentication__Claims__Permissions__0="realm_access.roles"
export Authentication__Claims__Permissions__1="scope"
```

A variable replaces one array element by index: redefine every element, otherwise those from `appsettings.json` remain.

As long as these settings are enough, no code file changes. For a provider with truly unusual tokens (permissions fetched from an API, encrypted claims...), only `ClaimsMappingTransformation.cs` needs adapting.

### Knowing the user in a module

Inject `ICurrentUser`, never `HttpContext`:

```csharp
internal sealed class ListMyOrdersHandler(OrdersDbContext db, ICurrentUser currentUser) : ...
{
    // currentUser.Id: stable identifier, whatever the provider
    // currentUser.HasPermission("orders:read")
}
```

## Rate limiting

[`RateLimitingExtensions`](../../src/Lab.Api/RateLimiting/RateLimitingExtensions.cs) applies a fixed window per client: the authenticated user (`ICurrentUser.Id`), otherwise the IP address. Beyond the limit, the API answers **429** as ProblemDetails with a `Retry-After` header.

| Key | Default | Purpose |
| --- | --- | --- |
| `RateLimiting:PermitLimit` | `100` | Requests allowed per client and window |
| `RateLimiting:WindowSeconds` | `60` | Window length |

Values are validated at startup (`ValidateOnStart`): an out-of-range value stops the application immediately. The `/health/*` probes are never limited.

**Behind a reverse proxy** (load balancer, ingress), the IP address seen by the API is the proxy's: all anonymous clients would share one quota. Enable forwarded headers in `Program.cs`, before `UseRateLimiter()`:

```csharp
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Add(new IPNetwork(IPAddress.Parse("10.0.0.0"), 8)); // your proxies' network
});
// ...
app.UseForwardedHeaders();
```

## CORS

A browser lets a web page call the API from another domain only if the API allows it. `Cors:AllowedOrigins` lists those origins:

```json
"Cors": { "AllowedOrigins": [ "https://app.contoso.com" ] }
```

Empty list (the default outside Development): no origin allowed, which suits an API called server to server. `UseCors()` runs before `UseAuthentication()`: the preflight request (`OPTIONS`) sent by the browser carries no token.

## Middleware order

```
UseExceptionHandler → UseStatusCodePages → UseCors → UseAuthentication → UseAuthorization → UseRateLimiter → endpoints
```

The limiter comes after authentication so it can count per user. `UseStatusCodePages` gives a ProblemDetails body to 401 and 403 responses, which have none by default.

## What the template does not do

- **HTTPS**: in containers, TLS is usually terminated by the ingress or load balancer. If the API is exposed directly, add `UseHttpsRedirection()` and `UseHsts()`.
- **Secrets**: the committed credentials (`lab`/`lab`) are for local use only. In production, read them from environment variables or the platform's secret store.
