# ADR-0001: Split the monolith into modules that talk through contracts and own their schema

- **Status:** Accepted
- **Date:** 2026-12-12

## Context

The application covers several business areas (in the sample, a catalog and orders) that change at different paces and may be owned by different people. Deploying them as separate services would add network calls, distributed transactions, separate pipelines and operational cost before any scaling need is proven. Keeping them in one undivided codebase lets areas reach into each other's code and tables, which makes a later split costly.

## Options considered

1. **One project per layer, no module boundaries**: simple, but nothing stops one area from using another's entities or tables.
2. **Microservices**: strong isolation and independent deployment, at the cost of distributed-system complexity from day one.
3. **Modular monolith with enforced boundaries**: one host and one deployment; each module is a project whose types are `internal`, exposes a public `<Module>.Contracts` project for other modules, and owns its PostgreSQL schema.

## Decision

Option 3.

- **Host** (`Lab.Api`): composes the modules and owns HTTP concerns shared by all of them (ProblemDetails, OpenAPI, health checks).
- **Shared kernel** (`Lab.Shared`): the in-house mediator and its behaviors, endpoint discovery, shared exceptions and module database registration. It knows no module.
- **Modules** (`Lab.Modules.<Name>`): only the `<Name>Module` entry class is public. Inside, use cases are vertical slices (`Features/<UseCase>/`) and entities live in `Domain/`.
- **Contracts** (`Lab.Modules.<Name>.Contracts`): interfaces and DTOs that other modules may use, with no dependencies. Calls between modules are synchronous, in-process method calls.
- **Data**: one database, one `DbContext` and one schema per module, with its own migrations history table. No foreign keys across schemas; a module keeps a copy of the data it needs from another module.

## Consequences

- Modules can be developed and tested in isolation, and the architecture tests fail the build when a module references another module's implementation, exposes a public type other than its entry class, or shares a schema.
- Extracting a module to a service later means replacing its contract implementation with an HTTP or messaging client and moving its schema; no other module reads its tables.
- Synchronous contract calls couple availability and transactions: a command that changes two modules is not atomic. Add integration events with an outbox when a use case needs eventual consistency across modules.
- Some data is duplicated between modules (for example the item title stored on an order). This is intended: each module owns the data it serves.
- Every module repeats a little wiring (`Add<Name>Module`, its `DbContext`, its schema constant).
