# Ajouter une feature

**Français** | [English](en/adding-a-feature.md)

Un cas d'utilisation, c'est une slice : un dossier, et dedans un fichier par type (commande ou requête, DTO, validateur, handler, endpoint). Cette page montre une commande sur une feature existante, puis une nouvelle feature avec son entité.

## Nouvelle slice : renommer un élément

### 1. Créer les fichiers de la slice

Dossier `src/Lab.Api/Features/Items/RenameItem/`, un fichier par type (pattern CQRS). Tous les fichiers partagent le namespace de la slice.

`RenameItemCommand.cs`, la commande : ce que l'appelant demande :

```csharp
using Lab.Api.Common.Messaging;

namespace Lab.Api.Features.Items.RenameItem;

public sealed record RenameItemCommand(Guid Id, string Title) : IRequest<RenameItemResponse>;
```

`RenameItemBody.cs`, le corps JSON de la requête HTTP (l'identifiant vient de la route) :

```csharp
namespace Lab.Api.Features.Items.RenameItem;

public sealed record RenameItemBody(string Title);
```

`RenameItemResponse.cs`, le DTO renvoyé par l'API :

```csharp
namespace Lab.Api.Features.Items.RenameItem;

public sealed record RenameItemResponse(Guid Id, string Title);
```

`RenameItemValidator.cs`, les règles de forme :

```csharp
using FluentValidation;
using Lab.Api.Domain.Items;

namespace Lab.Api.Features.Items.RenameItem;

public sealed class RenameItemValidator : AbstractValidator<RenameItemCommand>
{
    public RenameItemValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty().WithMessage("Le titre est obligatoire.")
            .MaximumLength(Item.TitleMaxLength).WithMessage($"Le titre ne doit pas dépasser {Item.TitleMaxLength} caractères.");
    }
}
```

`RenameItemHandler.cs`, le cas d'utilisation :

```csharp
using Lab.Api.Common.Exceptions;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Persistence;
using Lab.Api.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Features.Items.RenameItem;

public sealed class RenameItemHandler(AppDbContext db) : IRequestHandler<RenameItemCommand, RenameItemResponse>
{
    public async Task<RenameItemResponse> HandleAsync(RenameItemCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await db.Items.SingleOrDefaultAsync(item => item.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), request.Id);

        item.Rename(request.Title);   // la règle métier reste dans l'entité
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            throw new ConflictException($"Un élément porte déjà le titre « {item.Title} ».");
        }

        return new RenameItemResponse(item.Id, item.Title);
    }
}
```

`RenameItemEndpoint.cs`, la route HTTP, qui ne parle qu'à `ISender` :

```csharp
using Lab.Api.Common.Endpoints;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Security;

namespace Lab.Api.Features.Items.RenameItem;

public sealed class RenameItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("/items/{id:guid}/title", async (Guid id, RenameItemBody body, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.SendAsync(new RenameItemCommand(id, body.Title), cancellationToken)))
            .WithName("RenameItem")
            .WithTags("Items")
            .RequireAuthorization(AuthorizationPolicies.ItemsWrite)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
}
```
`RequireAuthorization` est obligatoire sur une slice qui écrit : sans lui, `EndpointSecurityConventionTests` échoue. `Produces...` décrit les réponses d'erreur dans le document OpenAPI.

Rien d'autre à brancher : l'endpoint, le handler et le validateur sont découverts au démarrage, et le pipeline (journalisation, validation) s'applique.

### 2. Tester

| Quoi | Où | Type de test |
| --- | --- | --- |
| Le validateur | `tests/Lab.UnitTests/Features/Items/RenameItem/RenameItemValidatorTests.cs` | Unitaire |
| Une nouvelle règle de l'entité | `tests/Lab.UnitTests/Domain/Items/ItemTests.cs` | Unitaire |
| Le handler et l'endpoint (200, 400, 401, 404, 409) | `tests/Lab.IntegrationTests/Features/Items/ItemEndpointsTests.cs`, avec `factory.CreateWriterClient()` | Intégration (PostgreSQL) |

Ajoutez aussi une requête dans `src/Lab.Api/Lab.Api.http`.

## Nouvelle feature : des projets

1. **Entité** : `src/Lab.Api/Domain/Projects/Project.cs`. Constructeur privé pour EF Core, méthode de fabrique `Create`, état modifié uniquement par des méthodes qui vérifient les règles et lèvent `DomainException`. Prenez `Item` pour modèle.
2. **Configuration EF Core** : `src/Lab.Api/Common/Persistence/Configurations/ProjectConfiguration.cs`, qui implémente `IEntityTypeConfiguration<Project>` (table, clé, longueurs, index). Elle est appliquée automatiquement.
3. **DbSet** : ajoutez `public DbSet<Project> Projects => Set<Project>();` dans `AppDbContext`.
4. **Migration** : `dotnet ef migrations add AddProjects --project src/Lab.Api --output-dir Common/Persistence/Migrations` (voir [Persistance › Migrations](persistence.md#migrations)). Sans elle, `MigrationTests` échoue.
5. **Permission** : ajoutez `ProjectsWrite = "projects:write"` dans [`AuthorizationPolicies`](../src/Lab.Api/Common/Security/AuthorizationPolicies.cs) et sa politique dans `AddSecurity` (voir [Sécurité](security.md#autorisation--un-scope-par-permission)).
6. **Slices** : les dossiers `Features/Projects/CreateProject/` et `Features/Projects/GetProject/`, un fichier par type, sur le modèle ci-dessus.

## Règles à respecter

Les tests d'architecture les vérifient :

- Un dossier par slice, `Features/<Feature>/<Cas>/`, et un message nommé `<Cas>Command` ou `<Cas>Query`.
- Un type par fichier, et le fichier porte le nom du type.
- Un seul handler par message, un seul endpoint par slice (`<Cas>Endpoint`), dans la slice.
- Aucune référence vers une autre slice. Ce qui doit être partagé descend dans `Domain/` ou `Common/` (voir [Architecture › Partager du code entre slices](architecture.md#partager-du-code-entre-slices)).
- Les endpoints passent par `ISender`.
- Un endpoint qui écrit (`POST`, `PUT`, `PATCH`, `DELETE`) exige une autorisation.
