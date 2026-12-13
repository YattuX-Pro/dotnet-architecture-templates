# Architecture

**Français** | [English](en/architecture.md)

La solution suit la Clean Architecture : les règles métier sont au centre et toutes les dépendances pointent vers l'intérieur. Dans la couche Application, les cas d'utilisation sont organisés en vertical slices.

## Couches

| Projet | Responsabilité | Dépend de | Packages |
| --- | --- | --- | --- |
| `Lab.Domain` | Entités et leurs invariants, ports de persistance (`IUnitOfWork`, `I<Entité>Repository`), exceptions du domaine | Rien | Aucun |
| `Lab.Application` | Cas d'utilisation (commandes et requêtes), médiateur, pipeline behaviors, validateurs, DTO de réponse | Domain | FluentValidation, Mapster, `Microsoft.Extensions.*.Abstractions` |
| `Lab.Infrastructure` | `DbContext` EF Core, configurations des entités, implémentations des dépôts et du Unit of Work, health check | Application, Domain | EF Core, Npgsql |
| `Lab.Identity` | Comptes ASP.NET Core Identity, `AppIdentityDbContext` (schéma `identity`) et ses migrations, émission des JWT ; implémente `IIdentityService` et `ITokenService` | Application | ASP.NET Core Identity EF Core, Npgsql, `Microsoft.IdentityModel.JsonWebTokens` |
| `Lab.Api` | Composition root, endpoints Minimal API, gestionnaires d'exceptions, validation des JWT, `ICurrentUser`, OpenAPI, image conteneur | Application, Infrastructure, Identity | `Microsoft.AspNetCore.OpenApi`, JwtBearer, EF Core Design |

```mermaid
flowchart LR
    Api["Lab.Api"] --> Application
    Api --> Infrastructure
    Api --> Identity
    Identity["Lab.Identity"] --> Application
    Infrastructure["Lab.Infrastructure"] --> Application
    Application["Lab.Application"] --> Domain
    Infrastructure -.->|"implémente IUnitOfWork, IItemRepository"| Domain
    Domain["Lab.Domain"]
```

### Règles de dépendance

Ces règles sont vérifiées par [`LayerDependencyTests`](../tests/Lab.ArchitectureTests/Layers/LayerDependencyTests.cs) et font échouer le build si elles ne sont pas respectées :

- **Domain** ne référence aucune autre couche ni aucun framework : ni EF Core, ni ASP.NET Core, ni Mapster, ni FluentValidation.
- **Application** ne référence ni Infrastructure, ni Api, ni EF Core, ni ASP.NET Core.
- **Application** ne référence pas non plus Identity ni ASP.NET Core Identity : elle ne voit que ses ports `IIdentityService`, `ITokenService` et `ICurrentUser`.
- **Infrastructure** ne référence ni Identity ni Api.
- **Identity** ne référence ni Infrastructure, ni Api, ni Domain. Voir [Authentification](authentication.md).

Les ports sont déclarés dans le Domain et implémentés dans l'Infrastructure (inversion de dépendance). La couche Application ne voit jamais de types EF Core.

## Vue des composants

```mermaid
flowchart TB
    client(["Client HTTP"])

    subgraph api["Lab.Api"]
        endpoints["ItemEndpoints<br/>POST /items, GET /items/{id}"]
        errors["Gestionnaires d'exceptions<br/>exception → ProblemDetails"]
    end

    subgraph application["Lab.Application"]
        sender["Sender (ISender)"]
        logging["LoggingBehavior"]
        validation["ValidationBehavior"]
        handlers["Handlers des features<br/>CreateItem, GetItem"]
        sender --> logging --> validation --> handlers
    end

    subgraph domain["Lab.Domain"]
        exceptions["DomainException, NotFoundException,<br/>ConflictException"]
        item["Item<br/>entité et invariants"]
        ports["IUnitOfWork, IItemRepository"]
    end

    subgraph infrastructure["Lab.Infrastructure"]
        uow["UnitOfWork + ItemRepository"]
        dbcontext["AppDbContext (EF Core)"]
    end

    database[("PostgreSQL")]

    client -->|"requête JSON"| endpoints
    endpoints -->|"SendAsync(message)"| sender
    handlers -.->|"lève"| exceptions
    handlers --> item
    handlers --> ports
    uow -.->|"implémente"| ports
    uow --> dbcontext --> database
    exceptions -.->|"remonte jusqu'à"| errors
    errors -->|"400 / 404 / 409 / 500"| client
```

## Parcours d'une requête

### Commande : `POST /items`

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant E as ItemEndpoints
    participant L as LoggingBehavior
    participant V as ValidationBehavior
    participant H as CreateItemCommandHandler
    participant U as UnitOfWork
    participant P as PostgreSQL
    participant X as Gestionnaires d'exceptions

    C->>E: POST /items { "title": "..." }
    E->>L: sender.SendAsync(CreateItemCommand)
    L->>V: next()
    V->>V: CreateItemCommandValidator
    alt forme invalide
        V--)L: ValidationException
        L--)X: journalisée en avertissement, relancée
        X-->>C: 400 ValidationProblemDetails (erreurs par champ)
    else valide
        V->>H: next()
        H->>H: Item.Create(title, now) applique les invariants
        H->>U: Items.ExistsWithTitleAsync(title)
        U->>P: SELECT
        alt titre déjà utilisé
            H--)L: ConflictException
            L--)X: journalisée en avertissement, relancée
            X-->>C: 409 ProblemDetails
        else titre libre
            H->>U: Items.Add(item), SaveChangesAsync()
            U->>P: INSERT (une seule transaction)
            H-->>L: CreateItemResponse
            L-->>E: CreateItemResponse
            E-->>C: 201 Created, Location: /items/{id}
        end
    end
    Note over X: Toute autre exception est une panne :<br/>500 ProblemDetails avec traceId, sans détail technique.
```

### Requête : `GET /items/{id}`

`GetItemQuery` n'a pas de validateur : `ValidationBehavior` laisse passer directement, et rien n'est enregistré.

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
    participant X as Gestionnaires d'exceptions

    C->>E: GET /items/{id}
    E->>L: sender.SendAsync(GetItemQuery)
    L->>V: next()
    V->>H: next() (aucun validateur)
    H->>U: Items.GetByIdAsync(id)
    U->>P: SELECT (sans tracking)
    alt introuvable
        H--)L: NotFoundException
        L--)X: journalisée en avertissement, relancée
        X-->>C: 404 ProblemDetails
    else trouvé
        H-->>L: GetItemResponse
        L-->>E: GetItemResponse
        E-->>C: 200 OK
    end
```

## Conventions de dossiers

Deux règles s'appliquent partout :

1. **Un type par fichier**, et le namespace correspond au dossier.
2. **Un dossier ne contient que des types d'un même rôle.** Le nom du dossier indique ce rôle.

La couche Application est organisée **par feature, puis par cas d'utilisation**. Tout ce qu'il faut pour comprendre ou modifier un cas d'utilisation se trouve dans un seul dossier.

```
src/Lab.Domain/
├── Abstractions/            IUnitOfWork                          ports communs à toutes les features
├── Exceptions/              DomainException, NotFoundException, ConflictException
└── Items/
    ├── Entities/            Item
    └── Repositories/        IItemRepository

src/Lab.Application/
├── DependencyInjection.cs                                        AddApplication() ; seul fichier à la racine
├── Messaging/
│   ├── Interfaces/          IRequest, IRequestHandler, IPipelineBehavior, ISender
│   └── Senders/             Sender
├── Behaviors/               LoggingBehavior, ValidationBehavior
└── Features/
    └── Items/
        ├── Commands/
        │   └── CreateItem/  CreateItemCommand, CreateItemCommandHandler,
        │                    CreateItemCommandValidator, CreateItemResponse
        └── Queries/
            └── GetItem/     GetItemQuery, GetItemQueryHandler, GetItemResponse

src/Lab.Infrastructure/
├── DependencyInjection.cs                                        AddInfrastructure(configuration)
└── Persistence/
    ├── Contexts/            AppDbContext
    ├── Configurations/      ItemConfiguration
    ├── Repositories/        ItemRepository
    ├── UnitsOfWork/         UnitOfWork
    └── Initializers/        DatabaseInitializer

src/Lab.Api/
├── Program.cs                                                    composition root
├── Endpoints/               ItemEndpoints
└── ExceptionHandlers/       Validation, Domain, NotFound, Conflict, Unhandled
```

### Conventions vérifiées

[`FolderConventionTests`](../tests/Lab.ArchitectureTests/Conventions/FolderConventionTests.cs) vérifie les points suivants :

| Règle | Exemple |
| --- | --- |
| Un type qui porte un suffixe de rôle vit dans le dossier de ce rôle | `*Repository` dans `Repositories/`, `*DbContext` dans `Contexts/`, `*ExceptionHandler` dans `ExceptionHandlers/`, `*UnitOfWork` dans `UnitsOfWork/` |
| Les interfaces de l'Application vivent dans un dossier `Interfaces/` | `ISender` dans `Messaging/Interfaces/` |
| Les interfaces du Domain vivent dans `<Feature>/Repositories/` ou `Abstractions/` | `IItemRepository`, `IUnitOfWork` |
| Les commandes vivent dans `Features/<Feature>/Commands/<Cas>/`, les requêtes dans `Features/<Feature>/Queries/<Cas>/` | `CreateItemCommand` dans `Commands/CreateItem/` |
| Le dossier du cas d'utilisation porte le nom du message | `GetItemQuery` doit être dans `Queries/GetItem/` |
| Handlers, validateurs, requêtes HTTP et réponses sont à côté de leur message | `CreateItemCommandHandler` dans `Commands/CreateItem/` |
| Les pipeline behaviors vivent dans `Behaviors/` | `LoggingBehavior<,>` |

Pour un nouveau rôle (par exemple `Specifications/`), créez son dossier et ajoutez une règle dans cette classe de tests.

Les autres règles d'architecture sont couvertes par [`MessagingConventionTests`](../tests/Lab.ArchitectureTests/Conventions/MessagingConventionTests.cs) et [`UnitOfWorkConventionTests`](../tests/Lab.ArchitectureTests/Conventions/UnitOfWorkConventionTests.cs). Voir [Tests](testing.md#tests-darchitecture).

## Notes de conception

- **Les entités protègent leurs invariants.** L'état ne change que par des méthodes qui valident les entrées (`Item.Create`, `Item.Rename`) et lèvent `DomainException` en cas de violation. EF Core utilise un constructeur privé sans paramètre.
- **Les identifiants sont générés dans le domaine** avec `Guid.CreateVersion7` : ils sont connus avant l'enregistrement et triés par date de création. La configuration EF déclare `ValueGeneratedNever()`.
- **Le temps est injecté** via `TimeProvider`, enregistré comme `TimeProvider.System` et remplacé par une horloge fixe dans les tests.
- **Les entités du domaine ne sortent jamais de la couche Application.** Chaque cas d'utilisation renvoie son propre record de réponse, même quand deux réponses ont la même forme, pour que les slices évoluent indépendamment.
- **Les endpoints ne décrivent que le cas qui réussit.** Les échecs sont des exceptions traitées de façon centralisée ; voir [Gestion des erreurs](error-handling.md).

Les décisions de conception et leurs compromis sont documentés dans [`docs/adr`](adr/README.md).
