# ADR-0005: Keep identity provider specifics in one place

- **Status:** Accepted
- **Date:** 2026-12-13

## Context

The API validates JWTs issued by an external identity provider. Providers differ in where they put the user identifier and the permissions: `scope` as a space-separated string, `scp` in Entra ID, a `permissions` array in Auth0, nested `realm_access.roles` in Keycloak, namespaced claims elsewhere. Authorization used to read the `scope` claim directly, and the rate limiter read `sub`. Switching providers, or granting permissions through roles instead of scopes, would have meant editing several files, and nothing prevented slices from reading claims themselves.

## Options considered

1. **Read provider claims where they are needed**: simple at first, but provider knowledge spreads across the code.
2. **One provider-specific adapter per provider**: explicit, but every switch is a code change and the template would favor some providers.
3. **One configurable claims mapping**: after token validation, an `IClaimsTransformation` reads the claims named in configuration and adds normalized application claims (`app:user_id`, `app:permission`); everything else reads only those.

## Decision

Option 3. `src/Lab.Api/Common/Security` holds all identity code: JWT bearer setup, `ClaimsMappingOptions` (section `Authentication:Claims`, validated at startup), `ClaimsMappingTransformation` and `HttpCurrentUser`. The mapping accepts space-separated lists, repeated claims, JSON arrays and dotted paths into JSON claims, and drops any `app:` claim carried by the token. Permission policies require the normalized claim. Code that needs the caller injects `ICurrentUser`. `SecurityConventionTests` enforces that nothing outside the security folder depends on claims, authentication or token libraries, and that slices do not read `HttpContext`.

## Consequences

- Moving to Keycloak, Entra ID, Auth0, Okta or any OpenID Connect server changes configuration only; the security documentation lists starting values for each.
- A provider whose tokens need more than this (permissions fetched from an API, encrypted claims) is handled by changing `ClaimsMappingTransformation` alone.
- Endpoints still declare permissions by name with `RequireAuthorization`; permission names do not depend on the provider.
- One more indirection: reading a raw claim in a handler is no longer possible, by design.
