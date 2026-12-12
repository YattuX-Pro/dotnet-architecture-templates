# ADR-0002: Signal expected failures with exceptions mapped to ProblemDetails

- **Status:** Accepted
- **Date:** 2026-12-12

## Context

Use cases fail for expected reasons (invalid input, broken business rule, missing resource, conflicting state) and unexpected ones (bugs, infrastructure faults). Clients need one predictable error format, and operators need to correlate a failed response with server logs.

## Options considered

1. **Result types** (`Result<T>`, `OneOf`): failures are explicit in signatures, no exceptions for control flow. Every handler, behavior and endpoint must unwrap and translate results, which adds code to each slice.
2. **Typed exceptions translated centrally**: handlers and entities throw `DomainException`, `NotFoundException`, `ConflictException`; FluentValidation throws `ValidationException`; one `IExceptionHandler` per type in the host (`Lab.Api/ExceptionHandlers`) writes the response.
3. **Status codes decided in endpoints**: simple for small APIs, but spreads HTTP concerns and error formatting across endpoints.

## Decision

Option 2. Every error is written as RFC 9457 `ProblemDetails` with `instance` and `traceId`. Unknown exceptions produce a generic 500 whose body contains no exception data, in every environment.

## Consequences

- Handlers and endpoints describe the success path only; error mapping lives in one place.
- The contract is uniform and covered by integration tests that run without a database.
- Exceptions have a runtime cost; this is acceptable because they occur only on failure paths, not in loops.
- Failure modes are not visible in method signatures; they are documented on the handlers and in [Error handling](../en/error-handling.md).
- Adding a failure category means adding an exception, a handler registered before the catch-all, and a test.
