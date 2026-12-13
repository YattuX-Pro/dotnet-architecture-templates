# Architecture

**Français** | [English](en/architecture.md)

La solution est un **monolithe modulaire** : une seule application, un seul déploiement, mais découpée en modules indépendants qui ne communiquent que par des contrats publics et possèdent chacun leurs données. Les décisions sont décrites dans l'[ADR-0001](adr/0001-modular-monolith-with-contracts.md).

## Vue d'ensemble

```mermaid
flowchart TB
    Host["Lab.Api (hôte)<br/>Program.cs, ProblemDetails, OpenAPI, santé,<br/>JWT, limitation de débit, OpenTelemetry"]
    subgraph Catalog["Module Catalog"]
        CatalogImpl["Lab.Modules.Catalog<br/>slices, Domain, CatalogDbContext (schéma catalog)"]
        CatalogContracts["Lab.Modules.Catalog.Contracts<br/>ICatalogApi, CatalogItem"]
    end
    subgraph Orders["Module Orders"]
        OrdersImpl["Lab.Modules.Orders<br/>slices, Domain, OrdersDbContext (schéma orders)"]
        OrdersContracts["Lab.Modules.Orders.Contracts<br/>OrderPlacedIntegrationEvent"]
    end
    Shared["Lab.Shared<br/>ISender, behaviors, IEndpoint, exceptions, base des modules,<br/>persistance, outbox et inbox, pagination, permissions"]
    Host --> CatalogImpl
    Host --> OrdersImpl
    CatalogImpl -->|implémente| CatalogContracts
    OrdersImpl -->|utilise| CatalogContracts
    OrdersImpl -->|publie| OrdersContracts
    CatalogImpl -->|s'abonne| OrdersContracts
    CatalogImpl --> Shared
    OrdersImpl --> Shared
    Host --> Shared
```

| Projet | Rôle | Peut référencer |
| --- | --- | --- |
| `Lab.Api` | Hôte : compose les modules, gère ce qui est commun au HTTP (erreurs, authentification, limitation de débit, CORS, télémétrie, sondes) | `Lab.Shared`, les modules |
| `Lab.Shared` | Noyau partagé : médiateur, behaviors, endpoints, exceptions, base d'un module et ses migrations, outbox et inbox, pagination, permissions (`ICurrentUser`, `AddPermissionPolicies`) | Aucun projet de la solution |
| `Lab.Modules.<Nom>` | Un module : ses cas d'utilisation, son domaine, ses données | `Lab.Shared`, ses Contracts, les Contracts des autres modules |
| `Lab.Modules.<Nom>.Contracts` | Ce que le module offre aux autres modules : interfaces, DTO et événements d'intégration | Rien |

## Un module

```
src/Modules/Catalog/
├── Lab.Modules.Catalog/
│   ├── CatalogModule.cs            Seul type public : AddCatalogModule(), le schéma « catalog », la politique d'écriture
│   ├── CatalogPermissions.cs       Permissions du module (catalog:write)
│   ├── Features/                   Une slice par cas d'utilisation
│   │   ├── CreateItem/                 POST /catalog/items (permission catalog:write)
│   │   │   ├── CreateItemCommand.cs
│   │   │   ├── CreateItemResponse.cs
│   │   │   ├── CreateItemValidator.cs
│   │   │   ├── CreateItemHandler.cs
│   │   │   └── CreateItemEndpoint.cs
│   │   ├── GetItem/                    GET /catalog/items/{id}
│   │   │   └── GetItemQuery.cs, GetItemResponse.cs, GetItemHandler.cs, GetItemEndpoint.cs
│   │   └── ListItems/                  GET /catalog/items?page=1&pageSize=20
│   │       └── ListItemsQuery.cs, ItemSummary.cs, ListItemsValidator.cs, ListItemsHandler.cs, ListItemsEndpoint.cs
│   ├── Domain/Item.cs              Entités et règles métier
│   ├── IntegrationEvents/          Réactions aux événements des autres modules (OrderPlacedHandler)
│   ├── Persistence/                CatalogDbContext, configurations EF Core, Migrations/
│   └── PublicApi/CatalogApi.cs     Implémentation de ICatalogApi
└── Lab.Modules.Catalog.Contracts/
    ├── ICatalogApi.cs
    └── CatalogItem.cs
```

Tout est `internal`, sauf la classe `<Nom>Module`. Les tests ont accès aux types internes par `InternalsVisibleTo`.

À l'intérieur d'un module, chaque cas d'utilisation est une **vertical slice** : le dossier `Features/<Cas>/` suit le pattern CQRS, avec un type par fichier nommé comme le type (`<Cas>Command.cs` ou `<Cas>Query.cs`, `<Cas>Response.cs` et les autres DTO, `<Cas>Validator.cs`, `<Cas>Handler.cs`, `<Cas>Endpoint.cs`). Ces fichiers partagent le namespace de la slice ([ADR-0005](adr/0005-one-type-per-file-in-slices.md)). Le handler utilise directement le `DbContext` du module. `AddModuleComponents()` découvre les handlers, validateurs et endpoints du module : ajouter une slice ne modifie aucun autre fichier.

## Communication entre modules

Un module n'utilise jamais les types internes ni les tables d'un autre module. Il passe par le projet **Contracts** de cet autre module :

```mermaid
sequenceDiagram
    participant C as Client
    participant E as PlaceOrderEndpoint
    participant H as PlaceOrderHandler (Orders)
    participant A as ICatalogApi (Catalog.Contracts)
    participant D as OrdersDbContext
    C->>E: POST /orders
    E->>H: via ISender et le pipeline
    H->>A: GetItemAsync(itemId)
    A-->>H: CatalogItem ou null
    H->>D: Add(Order) + SaveChangesAsync
    E-->>C: 201 Created
```

- L'appel est synchrone et en mémoire : une simple méthode d'interface, résolue par l'injection de dépendances.
- Le contrat ne renvoie que des DTO (`CatalogItem`), jamais une entité.
- Le module qui consomme garde une copie des données dont il a besoin (`Order.ItemTitle`) : il ne relit pas le catalogue pour afficher une commande.
- Un `SaveChangesAsync` ne concerne qu'un module : il n'y a pas de transaction partagée entre modules.

Pour **prévenir** les autres modules d'un fait sans les appeler, un module publie un **événement d'intégration**, défini dans son projet Contracts. L'événement est écrit dans l'outbox du module, dans la même transaction que le changement, puis livré en tâche de fond aux modules abonnés, qui le traitent une seule fois grâce à leur inbox. Dans l'exemple, `Orders` publie `OrderPlacedIntegrationEvent` et `Catalog` augmente la quantité commandée de l'article. Voir [Événements entre modules](integration-events.md) et l'[ADR-0004](adr/0004-integration-events-with-outbox.md).

| Besoin | Mécanisme |
| --- | --- |
| La réponse d'un autre module conditionne la requête | Appel synchrone par une interface du contrat |
| Un autre module doit réagir, plus tard, à un fait | Événement d'intégration (cohérence à terme) |

## Sécurité

L'hôte configure une seule fois l'authentification JWT, la limitation de débit et CORS. Chaque module déclare ses propres **permissions** (`catalog:write`, `orders:write`) dans sa méthode `Add<Nom>Module()` et les exige sur ses endpoints d'écriture : un jeton qui donne des droits sur un module n'en donne aucun sur un autre. Voir [Sécurité](security.md).

## Données

Une seule base PostgreSQL, mais **un schéma par module** (`catalog`, `orders`) avec son propre `DbContext`, ses propres migrations, sa propre table d'historique des migrations et ses tables `outbox_messages` et `inbox_messages`. Aucune clé étrangère entre schémas. Voir [Persistance](persistence.md).

## Médiateur et pipeline

Le médiateur (`ISender`) et ses behaviors vivent dans `Lab.Shared` et sont communs à tous les modules. `AddMessaging()` enregistre le sender et le pipeline dans cet ordre :

1. `LoggingBehavior` : journalise le début, la fin, la durée et l'éventuelle erreur de chaque message.
2. `ValidationBehavior` : lance les validateurs du message et lève une `ValidationException` avec toutes les erreurs ; le handler n'est pas appelé.

Un behavior ajouté dans `Lab.Shared/Behaviors` et enregistré dans `AddMessaging()` s'applique à tous les modules.

## Règles vérifiées

Les tests d'architecture font échouer le build si une règle est violée :

| Règle | Test |
| --- | --- |
| Un module ne référence que les Contracts des autres modules | `ModuleBoundaryTests` |
| Les Contracts ne dépendent d'aucun projet de la solution | `ModuleBoundaryTests` |
| `Lab.Shared` ne dépend d'aucun module | `ModuleBoundaryTests` |
| Un module n'expose que sa classe `<Nom>Module` | `ModuleBoundaryTests` |
| Le domaine d'un module ne dépend ni d'EF Core, ni d'ASP.NET Core, ni de FluentValidation | `ModuleBoundaryTests` |
| Chaque module a un seul `DbContext`, dans son propre schéma, et deux modules n'ont jamais le même schéma | `ModuleBoundaryTests` |
| Chaque module a son outbox et son inbox ; ses migrations sont dans `Persistence/Migrations` | `ModuleBoundaryTests` |
| Un module ne s'abonne qu'à des événements définis dans des Contracts ; ces événements sont des records immuables | `ModuleBoundaryTests` |
| Aucun endpoint d'écriture sans autorisation | `EndpointSecurityConventionTests` (intégration) |
| Dans un module, une slice ne dépend d'aucune autre slice | `ModuleSliceTests` |
| Tout type de `Features/` est dans un dossier `Features/<Cas>/` | `ModuleSliceTests` |
| Un type par fichier, et le fichier porte le nom du type, slices comprises (`src/` et `tests/`, hors migrations) | `OneTypePerFileTests` |
| Seul `Lab.Api/Security` connaît les jetons et les claims ; les modules ne connaissent ni les claims, ni l'authentification, ni `HttpContext` | `SecurityConventionTests` |
| Une slice expose un seul endpoint, `<Cas>Endpoint` ; le message s'appelle `<Cas>Command` ou `<Cas>Query` et a un seul handler à côté de lui | `ModuleSliceTests` |
| Le validateur est dans la slice de son message ; les endpoints passent par `ISender` | `ModuleSliceTests` |

Les modules sont découverts à partir des références de l'hôte : un nouveau module est vérifié sans modifier les tests.
