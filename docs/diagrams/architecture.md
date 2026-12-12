# Architecture

La vue d'ensemble des couches et le parcours d'une requête POST /items sont dans le [README](../../README.md#3-architecture). Cette page complète avec trois autres vues.

## Dépendances entre projets

Les flèches pointent vers ce dont un projet dépend (références de projet). Tout converge vers le domaine. Cette règle est vérifiée par [LayerDependencyTests.cs](../../tests/Lab.ArchitectureTests/Layers/LayerDependencyTests.cs).

```mermaid
flowchart LR
    Api["Lab.Api<br/>Minimal APIs, ProblemDetails, OpenAPI"] --> Application
    Api --> Infrastructure
    Infrastructure["Lab.Infrastructure<br/>EF Core, PostgreSQL"] --> Application
    Application["Lab.Application<br/>Sender, behaviors, Features/<br/>FluentValidation, Mapster"] --> Domain
    Infrastructure -.->|"implémente IUnitOfWork et IItemRepository"| Domain
    Domain["Lab.Domain<br/>entités, règles, ports, exceptions<br/>aucun package"]
```

## Parcours d'une requête GET /items/{id}

Une lecture : pas de validateur pour `GetItemQuery`, donc `ValidationBehavior` laisse passer directement, et rien n'est enregistré.

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant E as ItemEndpoints
    participant L as LoggingBehavior
    participant V as ValidationBehavior
    participant H as GetItemQueryHandler
    participant U as UnitOfWork
    participant P as PostgreSQL
    participant X as ExceptionHandlers

    C->>E: GET /items/{id}
    E->>L: sender.SendAsync(GetItemQuery)
    L->>V: next()
    V->>H: next() (aucun validateur)
    H->>U: Items.GetByIdAsync(id)
    U->>P: SELECT
    alt élément introuvable
        H--)L: NotFoundException
        L--)X: avertissement dans les logs, puis l'exception continue
        X-->>C: 404 ProblemDetails
    else élément trouvé
        H-->>L: GetItemResponse (Mapster)
        L-->>E: GetItemResponse
        E-->>C: 200 OK
    end
```

## Des exceptions aux réponses HTTP

Les gestionnaires sont essayés dans l'ordre où [Program.cs](../../src/Lab.Api/Program.cs) les enregistre. Le premier qui reconnaît l'exception répond ; le dernier attrape tout le reste. Détails dans le guide [gestion-des-erreurs.md](../guide/gestion-des-erreurs.md).

```mermaid
flowchart LR
    ex(["Exception levée"]) --> v{"ValidationException ?"}
    v -->|oui| r400v["400 Requête invalide<br/>erreurs par champ"]
    v -->|non| d{"DomainException ?"}
    d -->|oui| r400d["400 Règle métier non respectée"]
    d -->|non| n{"NotFoundException ?"}
    n -->|oui| r404["404 Ressource introuvable"]
    n -->|non| c{"ConflictException ?"}
    c -->|oui| r409["409 Conflit"]
    c -->|non| r500["500 Erreur interne<br/>aucun détail technique"]
```

Chaque réponse est un ProblemDetails (`application/problem+json`) avec `instance` (la requête, par exemple `POST /items`) et `traceId` (le même que dans les logs).
