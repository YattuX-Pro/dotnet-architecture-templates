# Architecture

**Français** | [English](en/architecture.md)

La solution suit la **Vertical Slice Architecture** : le code est organisé par cas d'utilisation, pas par couche technique. Chaque cas d'utilisation (une *slice*) contient tout ce qu'il lui faut, de la route HTTP à la base de données, dans un seul dossier. Les décisions sont décrites dans l'[ADR-0001](adr/0001-vertical-slices-with-in-house-mediator.md) et l'[ADR-0004](adr/0004-one-type-per-file-in-slices.md).

## Organisation

```
src/Lab.Api/
├── Features/                       Les slices, regroupées par feature
│   └── Items/
│       ├── CreateItem/                 POST /items
│       │   ├── CreateItemCommand.cs
│       │   ├── CreateItemResponse.cs
│       │   ├── CreateItemValidator.cs
│       │   ├── CreateItemHandler.cs
│       │   └── CreateItemEndpoint.cs
│       ├── GetItem/                    GET /items/{id}
│       │   ├── GetItemQuery.cs
│       │   ├── GetItemResponse.cs
│       │   ├── GetItemHandler.cs
│       │   └── GetItemEndpoint.cs
│       └── ListItems/                  GET /items?page=&pageSize=
│           ├── ListItemsQuery.cs
│           ├── ItemSummary.cs
│           ├── ListItemsValidator.cs
│           ├── ListItemsHandler.cs
│           └── ListItemsEndpoint.cs
├── Domain/                         Entités et règles métier, sans EF Core ni ASP.NET Core
│   └── Items/Item.cs
├── Common/                         Code technique partagé par toutes les slices
│   ├── Messaging/                  ISender, IRequest, IRequestHandler, IPipelineBehavior, Sender
│   ├── Behaviors/                  LoggingBehavior, ValidationBehavior
│   ├── Endpoints/                  IEndpoint, découverte et branchement des routes
│   ├── Exceptions/                 DomainException, NotFoundException, ConflictException
│   ├── ExceptionHandlers/          Traduction des exceptions en ProblemDetails
│   ├── Persistence/                AppDbContext, configurations, migrations, initialisation
│   ├── Pagination/                 PagedResponse<T>, bornes de pagination
│   ├── Security/                   JWT, politiques d'autorisation, CORS
│   ├── RateLimiting/               Limitation de débit et ses options
│   └── Observability/              OpenTelemetry, sondes de santé
└── Program.cs                      Composition root
```

Un seul projet applicatif : les frontières sont tenues par des dossiers et vérifiées par les tests d'architecture, pas par des références entre projets.

## Anatomie d'une slice

Une slice est un dossier `Features/<Feature>/<Cas>/` qui suit le pattern CQRS : **un type par fichier**, et le fichier porte le nom du type, comme dans le template `yatt-clean`. On voit le rôle de chaque fichier sans l'ouvrir, et une modification ne touche que le fichier concerné.

| Fichier | Rôle |
| --- | --- |
| `<Cas>Command.cs` ou `<Cas>Query.cs` | Le message : une commande modifie, une requête lit. Record qui implémente `IRequest<<Cas>Response>` |
| `<Cas>Response.cs` | Ce que renvoie l'API (DTO). L'entité ne sort jamais de la slice. Une slice peut avoir d'autres DTO, chacun dans son fichier (`ItemSummary.cs` dans `ListItems/`) |
| `<Cas>Validator.cs` (facultatif) | Règles de forme FluentValidation, appliquées par `ValidationBehavior` |
| `<Cas>Handler.cs` | Le cas d'utilisation. Utilise `AppDbContext` et les entités du domaine |
| `<Cas>Endpoint.cs` | La route HTTP (`IEndpoint`). N'appelle que `ISender` |

Les fichiers d'une slice partagent le même namespace (`Lab.Api.Features.Items.CreateItem`) : ils se voient sans `using`, et restent invisibles des autres slices.

Handlers, validateurs et endpoints sont découverts automatiquement : ajouter une slice ne modifie ni `Program.cs` ni aucun autre fichier.

## Parcours d'une requête

```mermaid
sequenceDiagram
    participant C as Client
    participant E as CreateItemEndpoint
    participant S as ISender
    participant L as LoggingBehavior
    participant V as ValidationBehavior
    participant H as CreateItemHandler
    participant D as AppDbContext
    C->>E: POST /items
    E->>S: SendAsync(CreateItemCommand)
    S->>L: HandleAsync
    L->>V: next()
    V->>H: next() si la commande est valide
    H->>D: AnyAsync / Add / SaveChangesAsync
    H-->>E: CreateItemResponse
    E-->>C: 201 Created
```

Une exception levée par le validateur, l'entité ou le handler remonte jusqu'aux gestionnaires de `Common/ExceptionHandlers`, qui écrivent une réponse `ProblemDetails`. Voir [Gestion des erreurs](error-handling.md).

## Partager du code entre slices

Une slice ne dépend d'aucune autre slice. Quand deux slices ont besoin du même code :

| Ce qui est partagé | Où le mettre |
| --- | --- |
| Une règle métier, un invariant | Une méthode de l'entité dans `Domain/` |
| Une requête réutilisée | Une méthode d'extension sur `IQueryable<T>` dans `Domain/<Feature>/` si elle exprime une règle métier, sinon une copie dans chaque slice |
| Un comportement transverse (journalisation, transaction, autorisation) | Un `IPipelineBehavior` dans `Common/Behaviors` |
| Un service technique (horloge, envoi d'e-mail) | Une interface et son implémentation dans `Common/` |

Dupliquer quelques lignes entre deux slices est acceptable : c'est ce qui permet de modifier une slice sans risque pour les autres.

## Médiateur et pipeline

`ISender` est le même médiateur minimal que dans le template `yatt-clean`. `AddMessaging()` enregistre le sender, chaque handler, chaque validateur, puis le pipeline dans cet ordre :

1. `LoggingBehavior` : journalise le début, la fin, la durée et l'éventuelle erreur de chaque message (Warning pour une erreur client, Error pour une panne).
2. `ValidationBehavior` : lance tous les validateurs du message et lève une `ValidationException` avec toutes les erreurs ; le handler n'est pas appelé.

Pour ajouter un comportement, créez une classe qui implémente `IPipelineBehavior<TRequest, TResponse>` dans `Common/Behaviors` et enregistrez-la dans `AddMessaging()`.

## Règles vérifiées

Les tests d'architecture font échouer le build si une règle est violée :

| Règle | Test |
| --- | --- |
| Une slice ne dépend d'aucune autre slice | `SliceIsolationTests` |
| Tout type de `Features/` est dans un dossier `Features/<Feature>/<Cas>/` | `SliceIsolationTests` |
| `Common/` et `Domain/` ne dépendent pas des slices | `SliceIsolationTests` |
| `Domain/` ne dépend ni d'EF Core, ni d'ASP.NET Core, ni de FluentValidation, ni de la persistance | `SliceIsolationTests` |
| Une slice expose un seul endpoint, nommé `<Cas>Endpoint` | `SliceStructureTests` |
| Le message s'appelle `<Cas>Command` ou `<Cas>Query` et a un seul handler, dans sa slice | `SliceStructureTests` |
| Le validateur est dans la slice de son message | `SliceStructureTests` |
| Les endpoints passent par `ISender`, jamais directement par un handler | `SliceStructureTests` |
| Chaque type technique est dans le dossier de son rôle sous `Common/` | `FolderConventionTests` |
| Seul `Common/Security` connaît les jetons, les claims et l'authentification ; slices et domaine ne lisent pas `HttpContext` | `SecurityConventionTests` |
| Un type par fichier, et le fichier porte le nom du type, slices comprises (`src/` et `tests/`, hors migrations) | `OneTypePerFileTests` |
