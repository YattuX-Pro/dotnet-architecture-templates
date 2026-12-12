# dotnet-lab-template

Socle commun des 12 labs du **Yattara .NET Engineering Lab** : une API .NET 10 en Clean Architecture, testée, conteneurisée et intégrée en continu, prête à devenir le lab de la semaine.

> Ce README sert aussi de modèle : dans chaque lab, gardez les 9 rubriques et remplacez leur contenu.

## 1. Pourquoi ce lab ?

Chaque lab du programme doit respecter la même Definition of Done. Ce template la remplit une fois pour toutes, pour que les 15 heures de la semaine aillent au sujet étudié et non à la plomberie. La décision est expliquée dans [ADR-0001](docs/adr/0001-socle-commun-des-labs.md).

## 2. Ce que vous allez apprendre

- Organiser une solution en couches Domain, Application, Infrastructure et Api, avec des dépendances orientées vers le domaine.
- Centraliser les versions NuGet (Central Package Management) et les réglages de build (`Directory.Build.props`).
- Renvoyer les erreurs métier au format ProblemDetails (RFC 9457).
- Tester à trois niveaux : domaine, architecture, intégration contre un vrai PostgreSQL.

## 3. Architecture

### Vue d'ensemble

Les quatre couches, et le trajet d'une requête de haut en bas. Les flèches pleines montrent qui appelle qui ; les flèches en pointillés montrent qu'une classe **implémente** une interface déclarée ailleurs. Le domaine, au centre, ne dépend de personne : c'est l'Infrastructure qui s'adapte à lui (inversion de dépendance).

```mermaid
flowchart TB
    client(["Client HTTP"])

    subgraph api["Lab.Api"]
        endpoints["ItemEndpoints<br/>POST /items, GET /items/{id}"]
        errors["ExceptionHandlers<br/>exception → ProblemDetails"]
    end

    subgraph application["Lab.Application"]
        sender["Sender<br/>(ISender)"]
        logging["LoggingBehavior<br/>journalise chaque message"]
        validation["ValidationBehavior<br/>FluentValidation"]
        handlers["Handlers de Features/<br/>CreateItem, GetItem"]
        sender --> logging --> validation --> handlers
    end

    subgraph domain["Lab.Domain"]
        exceptions["DomainException, NotFoundException,<br/>ConflictException"]
        item["Item<br/>entité et règles métier"]
        ports["IUnitOfWork, IItemRepository<br/>ports (interfaces)"]
    end

    subgraph infrastructure["Lab.Infrastructure"]
        uow["UnitOfWork + ItemRepository"]
        dbcontext["AppDbContext<br/>EF Core"]
    end

    database[("PostgreSQL")]

    client -->|"requête JSON"| endpoints
    endpoints -->|"SendAsync(message)"| sender
    handlers -.->|"lève"| exceptions
    handlers --> item
    handlers --> ports
    uow -.->|"implémente"| ports
    uow --> dbcontext --> database
    exceptions -.->|"remonte jusqu'à l'Api"| errors
    errors -->|"400 / 404 / 409 / 500"| client
```

### Parcours d'une requête POST /items

Ce qui se passe quand un client crée un élément, avec les trois issues possibles : succès, requête invalide, titre déjà pris. Toutes les erreurs repartent au même format, ProblemDetails (RFC 9457), avec un `traceId` pour retrouver la ligne de log correspondante.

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
    participant X as ExceptionHandlers

    C->>E: POST /items { "title": "..." }
    E->>L: sender.SendAsync(CreateItemCommand)
    Note over L: « Début de CreateItemCommand »
    L->>V: next()
    V->>V: CreateItemCommandValidator
    alt titre vide ou trop long
        V--)L: ValidationException
        L--)X: avertissement dans les logs, puis l'exception continue
        X-->>C: 400 ValidationProblemDetails (erreurs par champ)
    else forme valide
        V->>H: next()
        H->>H: Item.Create(title, now) applique les règles du domaine
        H->>U: Items.ExistsWithTitleAsync(title)
        U->>P: SELECT
        alt titre déjà utilisé
            H--)L: ConflictException
            L--)X: avertissement dans les logs, puis l'exception continue
            X-->>C: 409 ProblemDetails
        else titre libre
            H->>U: Items.Add(item) puis SaveChangesAsync()
            U->>P: INSERT INTO items (une seule transaction)
            H-->>L: CreateItemResponse (Mapster)
            Note over L: « Fin de CreateItemCommand en … ms »
            L-->>E: CreateItemResponse
            E-->>C: 201 Created + Location: /items/{id}
        end
    end
    Note over X: Toute autre exception est une panne : 500 ProblemDetails,<br/>sans détail technique, avec le traceId.
```

### Les projets

```
src/
├── Lab.Domain              entités, règles métier, ports (aucun package)
├── Lab.Application         cas d'utilisation, dépend du domaine seulement (+ Mapster)
├── Lab.Infrastructure      EF Core + PostgreSQL, implémente les ports
└── Lab.Api                 Minimal APIs, ProblemDetails, OpenAPI, /health
tests/
├── Lab.UnitTests           domaine et cas d'utilisation, sans base
├── Lab.ArchitectureTests   règle de dépendance et convention des dossiers (NetArchTest)
└── Lab.IntegrationTests    API complète + PostgreSQL via Testcontainers
```

### Un rôle par fichier, un rôle par dossier

Règle du projet : **un fichier contient un seul type**, et **un dossier ne regroupe que des types du même rôle**. Le namespace suit toujours le dossier.

Dans l'Application, les cas d'utilisation sont rangés **par feature, puis par cas d'utilisation** (*vertical slices*) : `Features/<Feature>/Commands/<Cas>/` contient la commande, son handler et ses DTO ; `Features/<Feature>/Queries/<Cas>/` la même chose pour une requête. Tout ce qu'il faut pour comprendre ou modifier un cas d'utilisation est dans un seul dossier.

```
src/Lab.Domain/
├── Abstractions/            IUnitOfWork              ports communs : regroupe les dépôts et enregistre
├── Exceptions/              DomainException          erreurs métier communes
└── Items/
    ├── Entities/            Item                     entités et leurs règles
    └── Repositories/        IItemRepository          ports (interfaces) de persistance
src/Lab.Application/
├── DependencyInjection.cs                            seul fichier à la racine : branche la couche
├── Messaging/
│   ├── Interfaces/          IRequest, IRequestHandler, IPipelineBehavior, ISender   contrats du médiateur
│   └── Senders/             Sender                   trouve le handler et le fait passer par le pipeline
├── Behaviors/               LoggingBehavior, ValidationBehavior   étapes du pipeline communes à tous les messages
└── Features/
    └── Items/                                        une feature = un dossier
        ├── Commands/                                 uniquement des commandes (elles modifient)
        │   └── CreateItem/      CreateItemCommand, CreateItemCommandHandler, CreateItemCommandValidator, CreateItemResponse
        └── Queries/                                  uniquement des requêtes (elles lisent)
            └── GetItem/         GetItemQuery, GetItemQueryHandler, GetItemResponse
src/Lab.Infrastructure/
├── DependencyInjection.cs
└── Persistence/
    ├── Contexts/            AppDbContext
    ├── Configurations/      ItemConfiguration        mapping EF Core des tables
    ├── Repositories/        ItemRepository           implémentations des ports (préparent, n'enregistrent pas)
    ├── UnitsOfWork/         UnitOfWork               crée les dépôts, enregistre en une seule transaction
    └── Initializers/        DatabaseInitializer      création de la base en développement
src/Lab.Api/
├── Program.cs                                        composition root
├── Endpoints/               ItemEndpoints
└── ExceptionHandlers/       un gestionnaire par erreur : Validation (400), Domain (400), NotFound (404), Conflict (409), Unhandled (500)
tests/Lab.UnitTests/         Domain/Items, Application/Features/Items/..., Application/Behaviors, Application/Messaging, Application/Mappings, Fakes/
tests/Lab.IntegrationTests/  Endpoints/, Fixtures/
tests/Lab.ArchitectureTests/ Layers/, Conventions/, Helpers/
```

Pour une nouvelle fonctionnalité (par exemple `Projects`), recopiez la même structure : `Domain/Projects/Entities`, `Application/Features/Projects/Commands/CreateProject/`, etc. La convention est vérifiée par [FolderConventionTests.cs](tests/Lab.ArchitectureTests/Conventions/FolderConventionTests.cs) : une interface de l'Application hors de `Interfaces/`, un `...Repository` hors de `Repositories/`, une commande hors de `Features/<Feature>/Commands/<Cas>/`, ou un handler qui n'est pas à côté de son message fait échouer les tests. Pour un nouveau rôle, créez son dossier et ajoutez sa règle dans ce test.

### Mapping avec Mapster

Les conversions entité → DTO passent par [Mapster](https://github.com/MapsterMapper/Mapster) : `item.Adapt<CreateItemResponse>()`. **Aucune configuration par feature** : Mapster associe tout seul les propriétés qui portent le même nom. Il suffit donc de nommer les propriétés du DTO comme celles de l'entité. Le test [MappingConventionTests](tests/Lab.UnitTests/Application/Mappings/MappingConventionTests.cs) parcourt toutes les réponses de `Features/<Feature>` et échoue si l'une d'elles a une propriété sans équivalent dans l'entité de `Domain/<Feature>/Entities` (sinon elle partirait vide, sans erreur).

### Unit of Work

`IUnitOfWork` rassemble tous les dépôts : un service n'injecte que lui et écrit `unitOfWork.Items.Add(item)`. Les dépôts **préparent** les modifications, mais ne les enregistrent jamais. C'est le cas d'utilisation qui décide quand tout part en base, en une seule transaction, avec `unitOfWork.SaveChangesAsync()`. Si une règle métier échoue avant, rien n'est écrit. Pour un nouveau dépôt, ajoutez sa propriété dans `IUnitOfWork` et `UnitOfWork` ; un test d'architecture le vérifie. Explications et exemples : [docs/guide/unit-of-work.md](docs/guide/unit-of-work.md).

D'autres diagrammes (dépendances entre projets, lecture GET /items/{id}, ordre des gestionnaires d'erreurs) sont dans [docs/diagrams/architecture.md](docs/diagrams/architecture.md).

## 4. Démarrage rapide

Prérequis : [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) et Docker.

```bash
# Tout lancer (API + PostgreSQL) en une commande
docker compose -f deploy/docker-compose.yml up --build
# API sur http://localhost:8080, OpenAPI sur /openapi/v1.json, santé sur /health

# Ou en local : la base dans Docker, l'API avec dotnet
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Lab.Api      # http://localhost:5080

# Build et tests (Docker requis pour les tests d'intégration)
dotnet build Lab.slnx
dotnet test --solution Lab.slnx
```

Des requêtes prêtes à l'emploi sont dans [src/Lab.Api/Lab.Api.http](src/Lab.Api/Lab.Api.http).

### Créer un nouveau lab depuis ce template

**Option 1, recommandée : le package NuGet `Yatt.Templates`.** Pas besoin de passer par GitHub ni par un script de renommage.

```bash
dotnet new install Yatt.Templates        # une seule fois par machine
dotnet new yatt-clean -o TaskFlow        # crée le dossier TaskFlow avec TaskFlow.slnx, src/TaskFlow.Api, etc.
cd TaskFlow
dotnet build TaskFlow.slnx && dotnet test --solution TaskFlow.slnx
```

Le nom passé à `-o` (ou `-n`) remplace le préfixe `Lab.` partout : solution, projets, dossiers et namespaces. `dotnet new update` récupère la dernière version publiée du template.

**Option 2 : le bouton GitHub.** **Use this template** → `dotnet-<sujet>-lab`, puis `./scripts/rename.sh TaskFlow`.

Ensuite, dans les deux cas :

1. Remplacez l'entité d'exemple `Item` par le premier agrégat du lab, puis créez la première migration : `dotnet ef migrations add Initial -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api`.
2. Mettez à jour ce README et écrivez l'ADR-0001 du lab.

### Faire évoluer et publier le template

Le dépôt du template contient deux fichiers en plus, qui ne sont pas copiés dans les projets générés :

- `.template.config/template.json` décrit le template pour `dotnet new` (nom court `yatt-clean`, remplacement de `Lab.`) ;
- `pack/Yatt.Templates.csproj` emballe tout le dépôt dans le package NuGet `Yatt.Templates`.

Le package peut contenir plusieurs templates. Pour en ajouter un (par exemple `yatt-modulith` ou `yatt-microservices`), créez un dossier `templates/<nom court>/` avec son propre `.template.config/template.json` (un `shortName` et une `identity` différents) : il est emballé automatiquement dans le même package, à côté de `yatt-clean`.

Tester une modification en local, sans rien publier :

```bash
dotnet pack pack/Yatt.Templates.csproj -c Release -o artifacts
dotnet new uninstall Yatt.Templates                       # retire la version déjà installée, s'il y en a une
dotnet new install artifacts/Yatt.Templates.1.0.0.nupkg
dotnet new yatt-clean -o /tmp/Essai
```

Publier une nouvelle version : poussez un tag SemVer, par exemple `git tag v1.1.0 && git push origin v1.1.0`. Le workflow [Package NuGet](.github/workflows/template-package.yml) construit le package avec la version du tag, génère un projet de test, le compile, lance ses tests, puis l'envoie sur nuget.org avec le secret `NUGET_API_KEY`.

## 5. Concepts expliqués pas à pas

| Concept | Où le voir |
| --- | --- |
| Entité qui protège ses règles | [Item.cs](src/Lab.Domain/Items/Entities/Item.cs) |
| Port déclaré dans le domaine | [IItemRepository.cs](src/Lab.Domain/Items/Repositories/IItemRepository.cs) |
| Cas d'utilisation sans HTTP ni base (handler) | [CreateItemCommandHandler.cs](src/Lab.Application/Features/Items/Commands/CreateItem/CreateItemCommandHandler.cs) |
| Commande et requête (CQRS), une tranche par cas d'utilisation | [Commands/CreateItem/](src/Lab.Application/Features/Items/Commands/CreateItem), [Queries/GetItem/](src/Lab.Application/Features/Items/Queries/GetItem) |
| Interface injectée dans l'API | [ISender.cs](src/Lab.Application/Messaging/Interfaces/ISender.cs) |
| Pipeline behavior : journalisation de chaque message | [LoggingBehavior.cs](src/Lab.Application/Behaviors/LoggingBehavior.cs), guide [pipeline-behaviors.md](docs/guide/pipeline-behaviors.md) |
| DTO propre à chaque cas d'utilisation | [CreateItemResponse.cs](src/Lab.Application/Features/Items/Commands/CreateItem/CreateItemResponse.cs), [GetItemResponse.cs](src/Lab.Application/Features/Items/Queries/GetItem/GetItemResponse.cs) |
| Mapping entité → DTO avec Mapster, sans configuration (`Adapt<T>()`) | [MappingConventionTests.cs](tests/Lab.UnitTests/Application/Mappings/MappingConventionTests.cs) |
| Adaptateur EF Core | [ItemRepository.cs](src/Lab.Infrastructure/Persistence/Repositories/ItemRepository.cs) |
| Unit of Work : un seul enregistrement par cas d'utilisation | [IUnitOfWork.cs](src/Lab.Domain/Abstractions/IUnitOfWork.cs), [UnitOfWork.cs](src/Lab.Infrastructure/Persistence/UnitsOfWork/UnitOfWork.cs) |
| Validation FluentValidation dans le pipeline → 400 avec le détail par champ | [ValidationBehavior.cs](src/Lab.Application/Behaviors/ValidationBehavior.cs), [CreateItemCommandValidator.cs](src/Lab.Application/Features/Items/Commands/CreateItem/CreateItemCommandValidator.cs), [ValidationExceptionHandler.cs](src/Lab.Api/ExceptionHandlers/ValidationExceptionHandler.cs) |
| Erreur métier → 400 ProblemDetails | [DomainExceptionHandler.cs](src/Lab.Api/ExceptionHandlers/DomainExceptionHandler.cs) |
| Composition root | [Program.cs](src/Lab.Api/Program.cs) |

Le guide détaillé se trouve dans [docs/guide](docs/guide/README.md).

## 6. Exercices

1. Ajoutez la règle « un titre ne peut pas commencer par un chiffre » en TDD, dans le domaine uniquement.
2. Remplacez `UnitOfWork` et `ItemRepository` par des implémentations en mémoire sans modifier Domain ni Application.
3. Ajoutez une référence de Lab.Domain vers EF Core et observez quel test échoue.
4. Ajoutez un endpoint `PUT /items/{id}` qui renomme un élément.
5. Remettez une méthode `SaveChangesAsync` dans `IItemRepository` et observez quel test échoue.

## 7. Tests

| Projet | Ce qu'il prouve | Base de données |
| --- | --- | --- |
| Lab.UnitTests | les règles métier et les cas d'utilisation | non |
| Lab.ArchitectureTests | la règle de dépendance entre couches, la convention « un rôle par dossier » et l'absence de SaveChanges dans les dépôts | non |
| Lab.IntegrationTests | l'API de bout en bout (201, 400 ProblemDetails, 404, /health) et le Unit of Work (commit, rollback) | PostgreSQL réel (Testcontainers) |

La CI GitHub Actions lance le build, les tests et la couverture à chaque push, puis construit l'image Docker. Dans le dépôt du template, un second workflow vérifie aussi que le package NuGet s'installe et génère un projet qui compile.

## 8. Décisions

- [ADR-0001 : un template commun pour les 12 labs](docs/adr/0001-socle-commun-des-labs.md)
- [Modèle d'ADR](docs/adr/0000-modele.md)

## 9. Pour aller plus loin

- [Architectures d'applications web courantes](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)
- [Injection de dépendances dans ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection?view=aspnetcore-10.0)
- [Gestion des erreurs et ProblemDetails](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0)
- [Tests d'intégration ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0)
- [Central Package Management](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management)
- [Testcontainers for .NET](https://dotnet.testcontainers.org/)

---

Conventions : branches `develop` (toutes les nouveautés, via pull request) et `main` (versions publiées), [Conventional Commits](https://www.conventionalcommits.org/fr/), versions SemVer (`v1.0.0` à la publication), licence [MIT](LICENSE). Aucun secret n'est versionné : les identifiants de `deploy/docker-compose.yml` et `appsettings.Development.json` ne servent qu'en local.
