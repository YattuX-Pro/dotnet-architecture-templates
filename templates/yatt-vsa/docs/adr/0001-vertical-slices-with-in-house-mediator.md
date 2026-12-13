# ADR-0001: Organize the API in vertical slices dispatched by an in-house mediator

- **Status:** Accepted; file layout of a slice amended by [ADR-0004](0004-one-type-per-file-in-slices.md)
- **Date:** 2026-12-12

## Context

Most changes to an HTTP API concern one use case at a time: a new endpoint, a new rule on an existing command, a new query. In a layered solution, such a change touches several projects (endpoint, message, handler, repository, mapping), and abstractions such as repositories are written even when a use case only needs one LINQ query. The template should keep each use case small, local and independent, while still applying cross-cutting concerns (logging, validation) uniformly and keeping business rules out of handlers.

## Options considered

1. **Layered projects** (as in Clean Architecture): strong isolation of the domain, but more files and indirection per use case.
2. **Vertical slices, endpoints calling handlers directly**: the fewest moving parts, but logging and validation must be repeated or implemented as HTTP endpoint filters.
3. **Vertical slices dispatched by a mediator library** (MediatR or similar): well known, but adds an external dependency whose licensing must be reviewed by every consumer.
4. **Vertical slices dispatched by an in-house mediator**: one project; each use case in `Features/<Feature>/<UseCase>/` with its endpoint, message, validator, handler and response; handlers use `AppDbContext` directly; a small `ISender` with a pipeline of behaviors applies cross-cutting concerns.

## Decision

Option 4. A slice is one file containing `<UseCase>Endpoint`, `<UseCase>Command` or `<UseCase>Query`, `<UseCase>Validator`, `<UseCase>Handler` and `<UseCase>Response`. Shared technical code lives in `Common/`, entities and their rules in `Domain/`. The mediator is the same minimal implementation as the `yatt-clean` template: four interfaces and one `Sender` class.

## Consequences

- Adding or changing a use case touches one folder; endpoints and handlers are discovered automatically.
- Handlers write the EF Core queries they need, with projections and `AsNoTracking` for reads; there are no repositories or Unit of Work to maintain.
- Slices must not depend on each other. Code needed by two slices moves to `Domain/` (business rules) or `Common/` (technical); architecture tests enforce this.
- Handlers depend on EF Core, so they are covered by integration tests against PostgreSQL rather than unit tests with fakes. Unit tests cover entities, validators, behaviors and the mediator.
- Business rules stay in entities, which remain free of EF Core and ASP.NET Core dependencies.
