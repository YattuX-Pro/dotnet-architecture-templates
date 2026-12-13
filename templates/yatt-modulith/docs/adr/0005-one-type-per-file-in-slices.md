# ADR-0005: One type per file inside a slice

- **Status:** Accepted
- **Date:** 2026-12-13

## Context

Each vertical slice of a module lived in a single file holding its command or query, response, validator, handler and endpoint. With authorization, OpenAPI metadata, pagination and integration events added, these files mixed five roles in a hundred lines. A reader had to open the file to find the handler, unrelated changes landed in the same diff, and the layout differed from the `yatt-clean` and `yatt-vsa` templates, where each CQRS type has its own file.

## Options considered

1. **Keep one file per slice**: the whole use case in one place, but files mix roles and grow with each concern.
2. **One file per type, grouped by role across the module** (`Commands/`, `Handlers/`, `Endpoints/`): familiar from layered code, but a use case is scattered again.
3. **One file per type, inside the slice folder**: `Features/<UseCase>/` keeps the use case together; each type lives in a file named after it.

## Decision

Option 3. A slice folder contains `<UseCase>Command.cs` or `<UseCase>Query.cs`, `<UseCase>Response.cs` (and any other DTO, each in its own file), `<UseCase>Validator.cs` when needed, `<UseCase>Handler.cs` and `<UseCase>Endpoint.cs`. The rule "one type per file, named after the type" applies to the whole solution, slices included; only generated EF Core migrations are exempt. `OneTypePerFileTests` enforces it.

## Consequences

- The role of each file is visible in the folder listing, and diffs stay focused on one role.
- The three templates share the same file layout for CQRS types.
- A slice has more files (four or five instead of one). They share one namespace, so they reference each other without `using` directives; module boundaries and slice isolation are unchanged.
