# Architecture

**Français** | [English](en/architecture.md)

La solution est un **monolithe modulaire** : une seule application, un seul déploiement, mais découpée en modules indépendants qui ne communiquent que par des contrats publics et possèdent chacun leurs données. Les décisions sont décrites dans l'[ADR-0001](adr/0001-modular-monolith-with-contracts.md).

## Vue d'ensemble

```mermaid
flowchart TB
    Host["Lab.Api (hôte)<br/>Program.cs, ProblemDetails, OpenAPI, santé"]
    subgraph Catalog["Module Catalog"]
        CatalogImpl["Lab.Modules.Catalog<br/>slices, Domain, CatalogDbContext (schéma catalog)"]
        CatalogContracts["Lab.Modules.Catalog.Contracts<br/>ICatalogApi, CatalogItem"]
    end
    subgraph Orders["Module Orders"]
        OrdersImpl["Lab.Modules.Orders<br/>slices, Domain, OrdersDbContext (schéma orders)"]
    end
    Shared["Lab.Shared<br/>ISender, behaviors, IEndpoint, exceptions, base des modules"]
    Host --> CatalogImpl
    Host --> OrdersImpl
    CatalogImpl -->|implémente| CatalogContracts
    OrdersImpl -->|utilise| CatalogContracts
    CatalogImpl --> Shared
    OrdersImpl --> Shared
    Host --> Shared
```

| Projet | Rôle | Peut référencer |
| --- | --- | --- |
| `Lab.Api` | Hôte : compose les modules, gère ce qui est commun au HTTP | `Lab.Shared`, les modules |
| `Lab.Shared` | Noyau partagé : médiateur, behaviors, endpoints, exceptions, enregistrement de la base d'un module | Aucun projet de la solution |
| `Lab.Modules.<Nom>` | Un module : ses cas d'utilisation, son domaine, ses données | `Lab.Shared`, ses Contracts, les Contracts des autres modules |
| `Lab.Modules.<Nom>.Contracts` | Ce que le module offre aux autres modules : interfaces et DTO | Rien |

## Un module

```
src/Modules/Catalog/
├── Lab.Modules.Catalog/
│   ├── CatalogModule.cs            Seul type public : AddCatalogModule() et le schéma « catalog »
│   ├── Features/                   Une slice par cas d'utilisation
│   │   ├── CreateItem/CreateItem.cs    POST /catalog/items
│   │   └── GetItem/GetItem.cs          GET /catalog/items/{id}
│   ├── Domain/Item.cs              Entités et règles métier
│   ├── Persistence/                CatalogDbContext, configurations EF Core
│   └── PublicApi/CatalogApi.cs     Implémentation de ICatalogApi
└── Lab.Modules.Catalog.Contracts/
    ├── ICatalogApi.cs
    └── CatalogItem.cs
```

Tout est `internal`, sauf la classe `<Nom>Module`. Les tests ont accès aux types internes par `InternalsVisibleTo`.

À l'intérieur d'un module, chaque cas d'utilisation est une **vertical slice** : `Features/<Cas>/<Cas>.cs` contient `<Cas>Endpoint`, `<Cas>Command` ou `<Cas>Query`, `<Cas>Validator`, `<Cas>Handler` et `<Cas>Response`. Le handler utilise directement le `DbContext` du module. `AddModuleComponents()` découvre les handlers, validateurs et endpoints du module : ajouter une slice ne modifie aucun autre fichier.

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
- Une commande qui modifie deux modules n'est pas atomique. Quand un cas d'utilisation demande une cohérence entre modules, ajoutez des événements d'intégration avec un outbox plutôt qu'une transaction partagée.

## Données

Une seule base PostgreSQL, mais **un schéma par module** (`catalog`, `orders`) avec son propre `DbContext` et sa propre table d'historique des migrations. Aucune clé étrangère entre schémas. Voir [Persistance](persistence.md).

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
| Dans un module, une slice ne dépend d'aucune autre slice | `ModuleSliceTests` |
| Tout type de `Features/` est dans un dossier `Features/<Cas>/` | `ModuleSliceTests` |
| Une slice expose un seul endpoint, `<Cas>Endpoint` ; le message s'appelle `<Cas>Command` ou `<Cas>Query` et a un seul handler à côté de lui | `ModuleSliceTests` |
| Le validateur est dans la slice de son message ; les endpoints passent par `ISender` | `ModuleSliceTests` |

Les modules sont découverts à partir des références de l'hôte : un nouveau module est vérifié sans modifier les tests.
