# Error handling

[Français](../error-handling.md) | **English**

Every error response uses a single format: `ProblemDetails` as defined by [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457), served as `application/problem+json`. Expected failures are expressed as typed exceptions raised by entities, validators or handlers, and translated to HTTP by dedicated handlers in the host (`Lab.Api/ExceptionHandlers`) ([ADR-0002](../adr/0002-exceptions-mapped-to-problem-details.md)).

## Exception types

Shared exceptions live in [`Lab.Shared/Exceptions`](../../src/Lab.Shared/Exceptions). Validation exceptions come from FluentValidation.

| Exception | Raised by | Meaning | Status |
| --- | --- | --- | --- |
| `FluentValidation.ValidationException` | `ValidationBehavior` | The message has an invalid shape; carries every failure | 400 (`ValidationProblemDetails`) |
| `DomainException` | Entities | A business invariant is violated | 400 |
| `NotFoundException(resourceName, key)` | Handlers | The requested resource does not exist | 404 |
| `ConflictException` | Handlers | The request conflicts with current state (for example a duplicate title, detected by the handler or by the unique index) | 409 |
| Any other exception | Anywhere | An unexpected fault | 500 |

Three other error responses come from the HTTP pipeline rather than from an exception. They use the same ProblemDetails format, with `instance` and `traceId`:

| Status | Produced by | When |
| --- | --- | --- |
| 401 | Authentication + `UseStatusCodePages` | Missing, expired or invalid token on a protected endpoint |
| 403 | Authorization + `UseStatusCodePages` | Valid token without the required permission (for example `orders:write` to create an item) |
| 429 | Rate limiting (`OnRejected`) | Client quota exceeded; `Retry-After` header |

See [Security](security.md).

Guidelines:

- Throw where the problem is detected: invariants in entities, existence and uniqueness checks in handlers.
- Endpoints never check for `null` or build error responses; they describe the success path only.
- Exception messages for 400, 404 and 409 are returned to the client as `detail`. Write them for API consumers and do not include sensitive data.

## Exception handlers

`Program.cs` registers one [`IExceptionHandler`](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling#iexceptionhandler) per exception type ([`Program.cs`](../../src/Lab.Api/Program.cs)). ASP.NET Core tries them **in registration order**; the first that returns `true` writes the response.

```mermaid
flowchart LR
    ex(["Exception"]) --> v{"ValidationException?"}
    v -->|yes| r400v["400 ValidationProblemDetails"]
    v -->|no| d{"DomainException?"}
    d -->|yes| r400d["400 ProblemDetails"]
    d -->|no| n{"NotFoundException?"}
    n -->|yes| r404["404 ProblemDetails"]
    n -->|no| c{"ConflictException?"}
    c -->|yes| r409["409 ProblemDetails"]
    c -->|no| r500["500 ProblemDetails<br/>generic message only"]
```

| Handler | Handles |
| --- | --- |
| [`ValidationExceptionHandler`](../../src/Lab.Api/ExceptionHandlers/ValidationExceptionHandler.cs) | `ValidationException`, grouped into `errors` by property name |
| [`DomainExceptionHandler`](../../src/Lab.Api/ExceptionHandlers/DomainExceptionHandler.cs) | `DomainException` |
| [`NotFoundExceptionHandler`](../../src/Lab.Api/ExceptionHandlers/NotFoundExceptionHandler.cs) | `NotFoundException` |
| [`ConflictExceptionHandler`](../../src/Lab.Api/ExceptionHandlers/ConflictExceptionHandler.cs) | `ConflictException` |
| [`UnhandledExceptionHandler`](../../src/Lab.Api/ExceptionHandlers/UnhandledExceptionHandler.cs) | Everything else; must stay last |

`UnhandledExceptionHandler` logs the exception at Error level with method, path and trace id, and returns a generic message. It deliberately does not pass the exception to the ProblemDetails service, so no message or stack trace can reach the client, whatever the environment.

`UseStatusCodePages()` also turns empty error responses produced by the framework (for example an unknown route) into `ProblemDetails`.

## Response contract

`AddProblemDetails` customizes every problem response with two extra members:

| Member | Value | Purpose |
| --- | --- | --- |
| `instance` | `"<METHOD> <path>"`, for example `"GET /catalog/items/0190…"` | Identifies the failing request |
| `traceId` | `Activity.Current.Id`, or `HttpContext.TraceIdentifier` | Correlates the response with server logs and traces |

Validation failure:

```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1",
  "title": "Requête invalide",
  "status": 400,
  "errors": {
    "Title": ["Le titre est obligatoire."]
  },
  "instance": "POST /catalog/items",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

Unexpected fault:

```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.1",
  "title": "Erreur interne",
  "status": 500,
  "detail": "Une erreur inattendue est survenue. Communiquez le traceId au support pour retrouver le détail dans les logs.",
  "instance": "POST /catalog/items",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

Titles and messages in the sample are in French. Change them in the handlers and validators to match your product.

## Logging

Exceptions raised inside a use case are logged once by `LoggingBehavior` before they reach the exception handlers: client errors (400, 404, 409) at Warning, faults at Error. Faults raised outside the pipeline are logged by `UnhandledExceptionHandler`. See [Architecture › Mediator and pipeline](architecture.md#mediator-and-pipeline).

## Adding an error type

Example: a `ForbiddenException` mapped to 403.

1. Create `ForbiddenException` in `Lab.Shared/Exceptions/`, so that every module can throw it.
2. Create `ForbiddenExceptionHandler` in `Lab.Api/ExceptionHandlers/`, modeled on `NotFoundExceptionHandler`: return `false` for other exceptions, set the status code and write a `ProblemDetails` through `IProblemDetailsService`.
3. Register it in `Program.cs` **before** `UnhandledExceptionHandler`.
4. Decide its log level in `LoggingBehavior`; client errors should be Warning, not Error.
5. Add a case to [`ErrorResponseTests`](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs).

## Testing

[`ErrorResponseTests`](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) uses [`ErrorApiFactory`](../../tests/Lab.IntegrationTests/Fixtures/ErrorApiFactory.cs), which runs the API in the `Production` environment and replaces `ISender` with a sender that throws the exception chosen by each test. It verifies the status code, content type, `instance`, `traceId` and the absence of technical details on 500, without Docker or a database.
