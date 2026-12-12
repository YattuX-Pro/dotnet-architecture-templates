# ADR-0002: Use an in-house mediator instead of a mediator library

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Endpoints should depend on a single abstraction to dispatch commands and queries, and cross-cutting concerns (logging, validation, later transactions or authorization) should apply to every use case without touching handlers. MediatR is the common choice in .NET, but its recent versions moved to a commercial license, and the template only needs request/response dispatch with a pipeline.

## Options considered

1. **MediatR**: well known, feature rich (notifications, streams, pre/post processors). Adds a dependency whose licensing must be reviewed by every consumer of the template.
2. **Other open-source mediators** (source-generated or reflection-based): free, but another external dependency with its own API and lifecycle.
3. **In-house mediator**: four small interfaces (`IRequest`, `IRequestHandler`, `IPipelineBehavior`, `ISender`) and one `Sender` class, about one hundred lines in total.
4. **No mediator**: endpoints call handlers directly. Simplest, but cross-cutting concerns must be repeated or implemented as endpoint filters tied to HTTP.

## Decision

Option 3. The template owns a minimal mediator in `Lab.Application/Messaging`, registered by assembly scanning, with behaviors composed in registration order.

## Consequences

- No third-party licensing or upgrade risk for the core dispatch path.
- The whole mechanism is readable and debuggable in the solution.
- Features such as notifications or streaming are not provided; add them when a real need appears.
- Dispatch uses a cached closed generic method and one reflection invoke per call. This is negligible for HTTP APIs; replace it with a source-generated dispatcher if profiling shows otherwise.
- Architecture tests enforce one handler per message and forbid endpoints from bypassing `ISender`.
