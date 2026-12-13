# ADR-0003: Ship security, observability and schema migrations as defaults

- **Status:** Accepted
- **Date:** 2026-12-13

## Context

A generated solution is meant to go to production with little extra work. Without explicit defaults, the first deployment reveals the same gaps every time: the schema only exists through `EnsureCreated`, write endpoints are open, nothing limits abusive clients, a database outage restarts every instance through a single health check, and production issues can only be investigated through raw console logs.

## Options considered

1. **Keep the template minimal** and document what to add. Each team then makes the same decisions again, often after the first incident.
2. **Ship the defaults, configured but neutral**: features are wired in code and driven by configuration, and stay inert where no infrastructure is available (no OTLP endpoint means no export; no CORS origin means no browser access).
3. **Add a full platform** (identity server, API gateway, secret store, collector). Too opinionated for a template and heavy to run locally.

## Decision

Option 2:

- **Schema**: versioned EF Core migrations. Development applies them at startup; production applies them before deployment with a bundle or an idempotent script. A test fails when the model changes without a migration.
- **Security**: JWT bearer validation configured from `Authentication:Schemes:Bearer` (`dotnet user-jwts` locally), one scope-based policy per permission, write endpoints required to declare a policy (enforced by a test), fixed-window rate limiting per user or IP with 429 ProblemDetails, CORS closed by default.
- **Resilience**: `EnableRetryOnFailure` on the Npgsql provider; uniqueness enforced by database indexes as well as handler checks.
- **Observability**: OpenTelemetry traces, metrics and logs, exported over OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set; JSON console logs outside Development; separate liveness and readiness probes.

## Consequences

- A generated solution runs locally with one `docker compose up`, telemetry included, and needs only configuration to reach production.
- Write calls need a token, including in local tests; integration tests issue real signed tokens rather than bypassing authentication.
- Opt-out is explicit: removing a default means deleting its registration and its tests, which keeps the decision visible in review.
- More packages to keep up to date; Dependabot and transitive pinning in `Directory.Packages.props` cover this.
- Teams still choose their identity provider, telemetry backend and deployment pipeline.
