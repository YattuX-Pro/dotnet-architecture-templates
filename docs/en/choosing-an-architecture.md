# Choosing an architecture

[Français](../choosing-an-architecture.md) | **English**

The package ships three templates. They share the same foundation (in-house mediator, FluentValidation, EF Core and PostgreSQL, `ProblemDetails`, unit, architecture and integration tests, Docker, CI): what differs is **how the code is organized and where the boundaries are**. This guide explains why each style exists, when to choose it, what it costs, and how to move from one to another if the project changes.

## In one sentence

| Template | The idea | Choose it if... |
| --- | --- | --- |
| [`yatt-vsa`](../../templates/yatt-vsa/README.en.md) | Code is organized **by use case**: one folder per slice, from the HTTP route to the database | ...you want to ship an API quickly and most of its use cases are independent of each other |
| [`yatt-clean`](../../templates/yatt-clean/README.en.md) | Code is organized **by layer**: the domain at the center, infrastructure outside, dependencies point inward | ...business rules are rich, must outlive the frameworks, and the API manages its own user accounts |
| [`yatt-modulith`](../../templates/yatt-modulith/README.en.md) | The application is split **into business modules** that own their data and talk only through contracts, in a single deployment | ...the product covers several business domains, several teams work on it, or you expect to extract services one day |

When in doubt, start with **`yatt-vsa`**: it is the easiest to read, and it is also how each module of `yatt-modulith` is organized, which makes moving from one to the other gradual (see [Evolving the architecture](#evolving-the-architecture)).

## Decision tree

```mermaid
flowchart TD
    start(["New .NET service"]) --> q1{"Several distinct business domains<br/>(catalog, orders, billing...)<br/>or several teams?"}
    q1 -- Yes --> modulith["yatt-modulith"]
    q1 -- No --> q2{"Rich, long-lived business rules<br/>to protect from frameworks?"}
    q2 -- Yes --> clean["yatt-clean"]
    q2 -- No --> q3{"Must the API manage its own<br/>accounts (sign-up, passwords)?"}
    q3 -- Yes --> clean
    q3 -- No --> vsa["yatt-vsa"]
```

This tree is a starting point, not a rule. The sections below detail the criteria.

## Comparison

| Criterion | `yatt-vsa` | `yatt-clean` | `yatt-modulith` |
| --- | --- | --- | --- |
| Unit of organization | The use case (slice) | The technical layer | The business module, then the slice inside it |
| Projects in `src/` | 1 (`Lab.Api`) | 5 (Domain, Application, Infrastructure, Identity, Api) | 2 + 2 per module (host, shared kernel, module and its Contracts) |
| Adding a use case | A new folder in `Features/`, nothing else touched | Files in Application, often also Domain, Infrastructure (repository) and Api (endpoint) | A new folder in the `Features/` of the module involved |
| Data access | `AppDbContext` directly in the handler | Repositories and Unit of Work declared in the Domain, implemented in Infrastructure | One `DbContext` and one PostgreSQL schema per module, used directly in the handler |
| Boundaries enforced by | Folders and architecture tests (no slice depends on another) | Project references and architecture tests (dependency rule) | Project references, `internal` visibility and architecture tests (a module only sees the other modules' Contracts) |
| Internal communication | No communication between slices: they share the domain and `Common/` | Direct calls between layers | Synchronous calls through Contracts, asynchronous integration events (outbox, inbox) |
| Authentication | Validates JWTs from an external server (Keycloak, Entra ID, Auth0...), permissions by configuration | Issues its own JWTs with ASP.NET Core Identity (`/auth/register`, `/auth/login`) | Validates JWTs from an external server, each module declares its permissions |
| Production baseline | Rate limiting, OpenTelemetry, liveness and readiness probes, CORS | Errors, health, Docker, CI | Same as `yatt-vsa`, plus the event outbox |
| Learning curve | Short: everything is in one folder | Medium: you need to know the layers and dependency inversion | Longer: modules, contracts, events, schemas |
| Structural cost | Low | Medium (indirections, mapping) | Highest (projects, contracts, eventual consistency) |

## Vertical Slice Architecture (`yatt-vsa`)

**Why.** In an API, most changes concern one specific use case: "place an order", "list items". Organizing code by layer means opening four or five folders for a single change. A slice groups everything that use case needs (message, validator, handler, endpoint, DTOs) in one folder, one type per file. You add a feature by adding a folder, and remove it by deleting the folder.

**When to choose it.**

- Small to medium business API, one team (roughly 1 to 8 people).
- Use cases are mostly independent: many simple reads and writes, few shared rules.
- You want to ship quickly and keep the code easy to read for newcomers.
- Authentication is delegated to an external server.

**When to avoid it.**

- Many business rules are shared by many use cases: without discipline they end up copied from slice to slice. Put them in `Domain/` (entities and their invariants), and move to `yatt-clean` if the domain becomes the heart of the project.
- Several business domains live side by side and keep growing: one project and one `DbContext` become hard to manage. Consider `yatt-modulith`.

**Trade-offs.** There are few abstractions, which is fast, but the handler depends directly on EF Core. This is deliberate: integration tests against a real PostgreSQL check actual behavior instead of mocked repositories.

## Clean Architecture (`yatt-clean`)

**Why.** Some applications are valuable mainly for their business rules: calculations, states, invariants. Clean Architecture puts those rules at the center (`Lab.Domain`, free of any framework) and makes every dependency point toward it. Infrastructure (EF Core, Identity, HTTP) plugs in through interfaces. The domain can be tested without a database or HTTP, and frameworks can change without touching the rules.

**When to choose it.**

- Rich domain: entities with invariants, rules that change often and that you want to test in isolation.
- Application expected to live for years, where frameworks will change before the rules do.
- A team that knows, or wants to learn, dependency inversion (medium team size, 3 to 10 people).
- The API must manage its own accounts (sign-up, sign-in, passwords): the template ships ASP.NET Core Identity in a dedicated project.

**When to avoid it.**

- Mostly CRUD APIs: layers, repositories and mapping add files without protecting anything useful.
- Small project or prototype: the structural cost is paid before it brings value.

**Trade-offs.** The dependency rule protects the domain, at the cost of more files and indirections per feature. Use cases are still organized as vertical slices inside the Application layer, which keeps some of the benefits of `yatt-vsa`.

## Modular monolith (`yatt-modulith`)

**Why.** When a product covers several business domains (catalog, orders, billing...), the main risk is no longer how one use case is organized but **coupling between domains**: one shared table, one direct call into another domain's class, and everything becomes entangled. The modular monolith splits the application into modules that own their data (one PostgreSQL schema each) and expose themselves only through public contracts. You keep the simplicity of one deployment, one database and one pipeline, with the boundaries you would have with microservices.

**When to choose it.**

- Several identified business domains, each with its own vocabulary and data.
- Several teams or sub-teams (from 2 teams, or more than 8 to 10 developers): each team can own one or more modules.
- You expect to extract some domains into separate services one day, but not today.
- You want to avoid microservices too early: networking, multiple deployments, distributed observability.

**When to avoid it.**

- A single business domain: modules, Contracts and events add ceremony without benefit. Use `yatt-vsa`.
- You need to deploy or scale one domain independently of the others **right now**: you need real services.

**Trade-offs.** Asynchronous exchanges between modules go through integration events (transactional outbox, idempotent inbox): reliable, but **eventually** consistent, not immediately. Boundaries must also be chosen carefully: a wrong split is expensive to fix. Start with few, broad modules and split when the need is clear.

## Team and project size

| Situation | Recommendation |
| --- | --- |
| Prototype, proof of concept, small internal service | `yatt-vsa` |
| One team, one business API, independent use cases | `yatt-vsa` |
| One team, a rich and long-lived domain, accounts managed by the API | `yatt-clean` |
| Several business domains, or several teams on the same product | `yatt-modulith` |
| A product that may need to become several services | `yatt-modulith` (extracting a module later costs less than merging services) |

The team sizes above are orders of magnitude. The real criterion is the number of business domains and the number of people changing the same code at the same time.

## Common mistakes

- **Starting with microservices.** The split happens before the real boundaries are known, and every mistake becomes a network contract to migrate. A modular monolith gives the same boundaries, cheaper to move.
- **Choosing Clean Architecture for a CRUD API.** Layers exist to protect business rules. Without rules, they protect nothing.
- **Sharing business code between slices.** A slice that calls another slice recreates the coupling you wanted to avoid (and the architecture tests forbid it). Shared behavior goes into the domain (`Domain/`), technical code into `Common/`.
- **Sharing tables between modules.** A module reads another module's data through its Contracts (`ICatalogApi`) or reacts to its events, never by querying its schema.

## Evolving the architecture

The initial choice is not final. The three templates use the same mediator, the same slice conventions (one type per file) and the same error contract: a use case's code can move without being rewritten.

```mermaid
flowchart LR
    vsa["yatt-vsa"] -- "several domains,<br/>several teams" --> modulith["yatt-modulith"]
    vsa -- "the domain becomes<br/>the heart of the project" --> clean["yatt-clean"]
    clean -- "several domains" --> modulith
    modulith -- "a module must be deployed<br/>or scaled on its own" --> services["Separate services"]
```

### From `yatt-vsa` to `yatt-modulith`

The most natural path: each module of `yatt-modulith` is organized like `yatt-vsa`.

1. Group features by business domain: `Features/Items` and `Features/Categories` become, for example, the Catalog module.
2. Create the module project and its Contracts project, and move the slice folders as they are: only namespaces change.
3. Split `AppDbContext` into one `DbContext` per module, each with its own schema, and generate one migration per module.
4. Replace every direct access to another domain's data with a call to its Contracts, or with an integration event.
5. Security keeps the same principle: claims mapping stays in the host, and each module declares its permissions with `AddPermissionPolicies`.

### From `yatt-vsa` to `yatt-clean`

When business rules grow and are shared by many slices:

1. Move `Domain/` into a `Lab.Domain` project with no dependencies.
2. Declare in the domain the repository interfaces the handlers need, and implement them in `Lab.Infrastructure`.
3. Move the slices (message, validator, handler, DTOs) into `Lab.Application`, and keep the endpoints in `Lab.Api`.

### From `yatt-clean` to `yatt-modulith`

When the application covers several domains, each domain becomes a module. Inside a module you can keep a layered organization if its domain is rich: the modular monolith's architecture tests check the boundaries **between** modules, not their internal organization. ASP.NET Core Identity authentication can become a module of its own, or be delegated to an external server (see the `yatt-modulith` security documentation).

### From `yatt-modulith` to separate services

A module already has what it takes to be extracted: its data in its own schema, a public API (its Contracts) and event-based exchanges.

1. Move the module into its own host and database (its schema and migrations go with it).
2. Replace the in-process implementation of its Contracts with an HTTP or gRPC client.
3. Route outbox events through a broker (RabbitMQ, Azure Service Bus, Kafka...) instead of in-process dispatch: the event format and the inbox idempotency stay the same.
4. The other modules do not change: they already depended on the Contracts, not on the module's code.

## Further reading

- [ADR-0002: several architecture templates in one package](../adr/0002-one-package-several-architecture-templates.md)
- Documentation of each template: [Clean Architecture](../../templates/yatt-clean/docs/en/README.md), [Vertical Slice Architecture](../../templates/yatt-vsa/docs/en/README.md), [Modular monolith](../../templates/yatt-modulith/docs/en/README.md)
