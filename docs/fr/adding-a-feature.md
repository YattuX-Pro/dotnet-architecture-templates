# Ajouter une feature

[English](../adding-a-feature.md) | **Français**

Ce guide couvre deux évolutions courantes :

- [ajouter un cas d'utilisation à une feature existante](#ajouter-un-cas-dutilisation) (une commande `RenameItem` exposée en `PUT /items/{id}`) ;
- [ajouter une nouvelle feature avec son propre agrégat](#ajouter-une-feature-avec-un-nouvel-agrégat) (`Projects`).

Dans tout le guide, `Lab` désigne le nom de votre solution.

## Les conventions en bref

| Élément | Emplacement | Nommage |
| --- | --- | --- |
| Commande | `Application/Features/<Feature>/Commands/<Cas>/` | `<Cas>Command : IRequest<<Cas>Response>` |
| Requête | `Application/Features/<Feature>/Queries/<Cas>/` | `<Cas>Query : IRequest<<Cas>Response>` |
| Handler | Même dossier que son message | `<Cas>CommandHandler`, `<Cas>QueryHandler` |
| Validateur (facultatif) | Même dossier que son message | `<Cas>CommandValidator : AbstractValidator<<Cas>Command>` |
| Réponse | Même dossier que son message | `<Cas>Response`, mêmes noms de propriétés que l'entité |
| Corps HTTP, s'il diffère du message | Même dossier que son message | `<Cas>Request` |
| Entité | `Domain/<Feature>/Entities/` | Nom au singulier |
| Port de dépôt | `Domain/<Feature>/Repositories/` | `I<Entité>Repository` |
| Implémentation du dépôt | `Infrastructure/Persistence/Repositories/` | `<Entité>Repository` |
| Configuration EF | `Infrastructure/Persistence/Configurations/` | `<Entité>Configuration` |
| Endpoints | `Api/Endpoints/` | `<Entité>Endpoints` avec une extension `Map<Entité>Endpoints` |

Tout cela est vérifié par les tests d'architecture. Un type mal placé ou mal nommé fait échouer `dotnet test`.

**Rien à enregistrer à la main** dans la couche Application : handlers et validateurs sont découverts par scan de l'assembly, et le pipeline s'applique à chaque message. **Mapster n'a besoin d'aucune configuration** : nommez les propriétés de la réponse comme celles de l'entité.

## Ajouter un cas d'utilisation

### 1. Étendre le domaine si besoin

Les règles métier appartiennent à l'entité. `Item.Rename` valide déjà le titre, donc l'entité ne change pas ici.

Le handler doit charger une entité **suivie** (tracked) pour la modifier (`GetByIdAsync` utilise `AsNoTracking` pour les lectures). Ajoutez une méthode au port et à son implémentation :

```csharp
// Domain/Items/Repositories/IItemRepository.cs
Task<Item?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken);

// Infrastructure/Persistence/Repositories/ItemRepository.cs
public Task<Item?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
    db.Items.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
```

Implémentez-la aussi dans le faux des tests unitaires [`InMemoryItemRepository`](../../tests/Lab.UnitTests/Fakes/InMemoryItemRepository.cs).

### 2. Créer la slice

```
src/Lab.Application/Features/Items/Commands/RenameItem/
├── RenameItemCommand.cs
├── RenameItemCommandHandler.cs
├── RenameItemCommandValidator.cs
├── RenameItemRequest.cs
└── RenameItemResponse.cs
```

```csharp
namespace Lab.Application.Features.Items.Commands.RenameItem;

public sealed record RenameItemCommand(Guid Id, string Title) : IRequest<RenameItemResponse>;

// Corps HTTP : l'identifiant vient de la route.
public sealed record RenameItemRequest(string Title);

public sealed record RenameItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);
```

```csharp
public sealed class RenameItemCommandValidator : AbstractValidator<RenameItemCommand>
{
    public RenameItemCommandValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty()
            .MaximumLength(Item.TitleMaxLength);
    }
}
```

```csharp
public sealed class RenameItemCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<RenameItemCommand, RenameItemResponse>
{
    public async Task<RenameItemResponse> HandleAsync(RenameItemCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await unitOfWork.Items.FindForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), request.Id);

        item.Rename(request.Title);                     // DomainException → 400
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return item.Adapt<RenameItemResponse>();
    }
}
```

Règles pour les handlers :

- Injectez `IUnitOfWork`, jamais un dépôt (`UnitOfWorkConventionTests`).
- Appelez `SaveChangesAsync` une seule fois, quand toutes les règles sont passées. N'utilisez `ExecuteInTransactionAsync` que si plusieurs enregistrements doivent être atomiques ([Persistance](persistence.md#transactions-explicites)).
- Signalez les échecs attendus avec les exceptions du domaine (`NotFoundException`, `ConflictException`, `DomainException`) ; ne renvoyez ni `null` ni code de statut ([Gestion des erreurs](error-handling.md)).
- Ne journalisez ni l'entrée, ni la sortie, ni les échecs ; `LoggingBehavior` s'en charge.

### 3. Ajouter l'endpoint

```csharp
// Api/Endpoints/ItemEndpoints.cs
group.MapPut("/{id:guid}", async (Guid id, RenameItemRequest body, ISender sender, CancellationToken cancellationToken) =>
{
    var item = await sender.SendAsync(new RenameItemCommand(id, body.Title), cancellationToken);
    return TypedResults.Ok(item);
});
```

Les endpoints ne décrivent que le cas qui réussit et ne dépendent que de `ISender`.

### 4. Tester

| Test | Projet | Emplacement |
| --- | --- | --- |
| Comportement du handler avec des faux (succès, introuvable, règle métier, un seul enregistrement) | `Lab.UnitTests` | `Application/Features/Items/Commands/RenameItem/RenameItemCommandHandlerTests.cs` |
| Règles du validateur | `Lab.UnitTests` | `Application/Features/Items/Commands/RenameItem/RenameItemCommandValidatorTests.cs` |
| Contrat HTTP (200, 400, 404) contre PostgreSQL | `Lab.IntegrationTests` | `Endpoints/ItemEndpointsTests.cs` |

Ajoutez une requête dans `Lab.Api.http` pour pouvoir essayer l'endpoint à la main. Voir [Tests](testing.md) pour les faux et fixtures disponibles.

## Ajouter une feature avec un nouvel agrégat

Exemple : un agrégat `Project` avec une commande `CreateProject`.

### Domain

```
src/Lab.Domain/Projects/
├── Entities/Project.cs
└── Repositories/IProjectRepository.cs
```

Modélisez l'entité comme `Item` : setters privés, constructeur privé sans paramètre pour EF Core, méthode de fabrique statique qui applique les invariants et génère l'identifiant avec `Guid.CreateVersion7(now)`.

Exposez le dépôt via le Unit of Work :

```csharp
// Domain/Abstractions/IUnitOfWork.cs
IProjectRepository Projects { get; }
```

### Infrastructure

```
src/Lab.Infrastructure/Persistence/
├── Configurations/ProjectConfiguration.cs     IEntityTypeConfiguration<Project>
└── Repositories/ProjectRepository.cs          internal sealed, dépend de AppDbContext
```

```csharp
// Persistence/Contexts/AppDbContext.cs
public DbSet<Project> Projects => Set<Project>();

// Persistence/UnitsOfWork/UnitOfWork.cs
private ProjectRepository? _projects;
public IProjectRepository Projects => _projects ??= new ProjectRepository(db);
```

Les configurations sont prises en compte par `ApplyConfigurationsFromAssembly`. Les dépôts ne sont pas enregistrés dans l'injection de dépendances ; le Unit of Work les crée pour qu'ils partagent son `DbContext`. Ajoutez une migration une fois le modèle prêt ([Persistance › Migrations](persistence.md#migrations)).

### Application et Api

```
src/Lab.Application/Features/Projects/
├── Commands/CreateProject/      CreateProjectCommand, ...Handler, ...Validator, CreateProjectResponse
└── Queries/GetProject/          GetProjectQuery, ...Handler, GetProjectResponse

src/Lab.Api/Endpoints/ProjectEndpoints.cs
```

```csharp
// Program.cs
app.MapProjectEndpoints();
```

### Tests

- Ajoutez une propriété `FakeUnitOfWork.Projects` et un dépôt en mémoire dans `tests/Lab.UnitTests/Fakes/` pour que les tests de handlers restent sans base.
- `MappingConventionTests` associe automatiquement chaque `Features/Projects/**/…Response` aux entités de `Domain/Projects/Entities` et échoue si une propriété de la réponse n'a pas de source.
- `UnitOfWorkConventionTests.Chaque_depot_est_expose_par_le_unit_of_work` échoue si `IProjectRepository` n'est pas exposé par `IUnitOfWork`.

## Quand une réponse ne correspond pas à l'entité

`MappingConventionTests` exige que chaque propriété d'une `…Response` ait une source de même nom dans l'entité de la feature, car sinon Mapster la laisserait vide sans aucune erreur. Quand une réponse a besoin d'une valeur que l'entité ne porte pas sous ce nom (un total calculé, un enfant aplati) :

- exposez-la de préférence sur l'entité comme propriété en lecture seule (`public int MemberCount => _members.Count;`), ce qui garde `Adapt<T>()` fonctionnel ; ou
- construisez la réponse explicitement dans le handler (`new GetProjectResponse(project.Id, project.Name, project.Members.Count)`) et excluez cette réponse du test de convention.

Évitez la configuration Mapster globale : elle éloigne de la slice une logique qui lui est propre.
