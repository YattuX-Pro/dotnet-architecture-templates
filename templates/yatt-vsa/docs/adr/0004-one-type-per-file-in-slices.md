# ADR-0004: One type per file inside a slice

- **Status:** Accepted
- **Date:** 2026-12-13
- **Amends:** [ADR-0001](0001-vertical-slices-with-in-house-mediator.md), on the file layout of a slice only

## Context

ADR-0001 put each slice in a single file holding its command or query, response, validator, handler and endpoint. With production concerns added (authorization, OpenAPI metadata, conflict handling, pagination), these files grew to around a hundred lines mixing five roles. A reader had to open the file to find the handler, a change to the route showed up in the same diff as a change to the rules, and the layout differed from the `yatt-clean` template, where each CQRS type has its own file.

## Options considered

1. **Keep one file per slice**: the whole use case in one place, but files mix roles and grow with each concern.
2. **One file per type, grouped by role across features** (`Commands/`, `Handlers/`, `Endpoints/`): familiar from layered code, but a use case is scattered again, which defeats vertical slices.
3. **One file per type, inside the slice folder**: `Features/<Feature>/<UseCase>/` keeps the use case together; each type lives in a file named after it.

## Decision

Option 3. A slice folder contains `<UseCase>Command.cs` or `<UseCase>Query.cs`, `<UseCase>Response.cs` (and any other DTO, each in its own file), `<UseCase>Validator.cs` when needed, `<UseCase>Handler.cs` and `<UseCase>Endpoint.cs`. The rule "one type per file, named after the type" now applies to the whole solution, slices included; only generated EF Core migrations are exempt. `OneTypePerFileTests` enforces it.

## Consequences

- The role of each file is visible in the folder listing, and diffs stay focused on one role.
- The layout matches `yatt-clean`, so moving between templates needs no adjustment.
- A slice has more files (four or five instead of one). They share one namespace, so they reference each other without `using` directives; slice isolation and naming rules are unchanged.
- The rest of ADR-0001 (vertical slices, in-house mediator, `AppDbContext` in handlers) still holds.
