# Ajouter une feature

**Français** | [English](en/adding-a-feature.md)

## Nouvelle slice dans un module

Un cas d'utilisation, c'est une slice dans le module qui possède les données : le dossier `src/Modules/<Nom>/Lab.Modules.<Nom>/Features/<Cas>/`, avec un fichier par type (pattern CQRS). Exemple, lister les commandes d'un article dans le module Orders, dans `Features/ListItemOrders/` :

`ListItemOrdersQuery.cs`, la requête :

```csharp
using Lab.Shared.Messaging;

namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed record ListItemOrdersQuery(Guid ItemId) : IRequest<ListItemOrdersResponse>;
```

`ListItemOrdersResponse.cs`, le DTO renvoyé :

```csharp
namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed record ListItemOrdersResponse(IReadOnlyList<ItemOrder> Orders);
```

`ItemOrder.cs`, un DTO de ligne :

```csharp
namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed record ItemOrder(Guid Id, int Quantity, DateTimeOffset PlacedAt);
```

`ListItemOrdersHandler.cs`, le cas d'utilisation :

```csharp
using Lab.Modules.Orders.Persistence;
using Lab.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed class ListItemOrdersHandler(OrdersDbContext db) : IRequestHandler<ListItemOrdersQuery, ListItemOrdersResponse>
{
    public async Task<ListItemOrdersResponse> HandleAsync(ListItemOrdersQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var orders = await db.Orders
            .AsNoTracking()
            .Where(order => order.ItemId == request.ItemId)
            .OrderByDescending(order => order.PlacedAt)
            .Select(order => new ItemOrder(order.Id, order.Quantity, order.PlacedAt))
            .ToListAsync(cancellationToken);
        return new ListItemOrdersResponse(orders);
    }
}
```

`ListItemOrdersEndpoint.cs`, la route HTTP :

```csharp
using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed class ListItemOrdersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/orders/by-item/{itemId:guid}", async (Guid itemId, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.SendAsync(new ListItemOrdersQuery(itemId), cancellationToken)))
            .WithName("ListItemOrders")
            .WithTags("Orders");
}
```
Tous les types sont `internal`. Rien d'autre à brancher : `AddModuleComponents()` trouve le handler et l'endpoint.

Une liste qui peut grandir sans limite doit être paginée : prenez [`ListItems`](../src/Modules/Catalog/Lab.Modules.Catalog/Features/ListItems/ListItemsHandler.cs) comme modèle (`page`, `pageSize` bornée à `Paging.MaxPageSize`, `PagedResponse<T>`, ordre total).

### Une slice d'écriture

Une slice qui crée, modifie ou supprime des données ajoute trois choses à son endpoint et à son handler :

```csharp
app.MapPost("/orders", async (PlaceOrderCommand command, ISender sender, CancellationToken cancellationToken) =>
    {
        var order = await sender.SendAsync(command, cancellationToken);
        return TypedResults.Created($"/orders/{order.Id}", order);
    })
    .WithName("PlaceOrder")
    .WithTags("Orders")
    .RequireAuthorization(OrdersPermissions.Write)     // 1. la permission du module
    .ProducesValidationProblem()                       // 2. les erreurs possibles, pour OpenAPI
    .ProducesProblem(StatusCodes.Status400BadRequest);
```

1. **Une permission du module** : `RequireAuthorization(<Nom>Permissions.Write)`. Le test [`EndpointSecurityConventionTests`](../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) échoue si un endpoint `POST`, `PUT`, `PATCH` ou `DELETE` n'exige aucune autorisation. Une nouvelle permission se déclare dans `<Nom>Permissions` et s'enregistre dans `Add<Nom>Module()` avec `AddScopePolicy`. Voir [Sécurité](security.md).
2. **Les réponses d'erreur** : `ProducesValidationProblem()`, `ProducesProblem(404)`, `ProducesProblem(409)` selon les cas, pour que le document OpenAPI les décrive.
3. **L'unicité en base** : si une valeur doit être unique, ajoutez un index unique et traduisez `DbUpdateException.IsUniqueViolation()` en `ConflictException`. Voir [Persistance › Écritures](persistence.md#écritures).

Si le changement de modèle touche la base, ajoutez une migration au module (voir [Persistance › Migrations](persistence.md#migrations)).

Tests : validateur et règles de l'entité dans `tests/Lab.UnitTests/Modules/<Nom>/`, slice de bout en bout dans `tests/Lab.IntegrationTests/Modules/<Nom>/`.

## Utiliser un autre module

Quand une slice a besoin de données d'un autre module, elle passe par le contrat de ce module, jamais par ses tables ou ses types internes.

1. **Dans le module qui possède les données**, ajoutez la méthode au contrat (`Lab.Modules.Catalog.Contracts/ICatalogApi.cs`) avec un DTO dédié, puis implémentez-la dans `PublicApi/CatalogApi.cs` avec une requête en lecture seule.
2. **Dans le module qui consomme**, référencez le projet Contracts (`<ProjectReference>` vers `Lab.Modules.Catalog.Contracts.csproj`) et injectez l'interface dans le handler, comme `PlaceOrderHandler` avec `ICatalogApi`.
3. Gardez dans le module consommateur une copie des données dont il a besoin plus tard (par exemple le titre de l'article sur la commande).

Ne référencez jamais `Lab.Modules.Catalog` depuis un autre module : le test `Un_module_ne_reference_que_les_Contracts_des_autres_modules` fait échouer le build.

## Prévenir les autres modules

Quand un fait dans un module doit avoir un effet dans un autre, sans que le premier attende ni connaisse le second, publiez un événement d'intégration :

1. **Le module qui publie** définit `<Fait>IntegrationEvent` (record immuable) dans son projet Contracts, et l'ajoute avec `db.AddIntegrationEvent(...)` avant son `SaveChangesAsync`.
2. **Le module qui s'abonne** référence ce projet Contracts et ajoute dans `IntegrationEvents/` un handler qui dérive de `IdempotentIntegrationEventHandler<TEvent, TContext>`.

L'effet arrive peu après la réponse (cohérence à terme), une seule fois même si l'événement est livré deux fois. Guide complet et exemple : [Événements entre modules](integration-events.md#ajouter-un-événement).

## Nouveau module

Exemple : un module `Shipping`.

1. **Projets** : créez `src/Modules/Shipping/Lab.Modules.Shipping/Lab.Modules.Shipping.csproj` sur le modèle de `Lab.Modules.Orders.csproj` (référence à `Lab.Shared`, `FrameworkReference` vers `Microsoft.AspNetCore.App`, `InternalsVisibleTo` pour les trois projets de tests). Créez `Lab.Modules.Shipping.Contracts` seulement quand un autre module en a besoin.
2. **Point d'entrée** : `ShippingModule.cs`, seul type public, avec `public const string Schema = "shipping";` et `AddShippingModule()` qui appelle `AddModuleDatabase<ShippingDbContext>(configuration, Schema)`, `AddModuleComponents(typeof(ShippingModule).Assembly)` et `AddAuthorizationBuilder().AddScopePolicy(ShippingPermissions.Write)`.
3. **Permissions** : `ShippingPermissions.cs` (internal) avec `public const string Write = "shipping:write";`.
4. **Données** : `Persistence/ShippingDbContext.cs` (internal) avec `modelBuilder.HasDefaultSchema(ShippingModule.Schema)` et `modelBuilder.ApplyIntegrationEventTables()`, et ses configurations dans `Persistence/Configurations/`.
5. **Domaine et slices** : `Domain/` pour les entités, `Features/<Cas>/` pour les cas d'utilisation.
6. **Première migration** :

   ```bash
   dotnet ef migrations add InitialCreate --project src/Modules/Shipping/Lab.Modules.Shipping \
     --startup-project src/Lab.Api --context ShippingDbContext --output-dir Persistence/Migrations
   ```

7. **Hôte** : référencez le projet depuis `src/Lab.Api/Lab.Api.csproj` et ajoutez `builder.Services.AddShippingModule(builder.Configuration);` dans `Program.cs`.
8. **Solution et tests** : ajoutez les projets à `Lab.slnx`, le module aux références de `Lab.UnitTests` si vous écrivez des tests unitaires pour lui, et son `DbContext` aux cas de [`MigrationTests`](../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs).

Les tests d'architecture découvrent le nouveau module à partir des références de l'hôte et lui appliquent toutes les règles : un seul `DbContext` dans son schéma, outbox et inbox présents, migrations au bon endroit, aucun type public hors `<Nom>Module`. La sonde `/health/ready` inclut automatiquement sa base, et son outbox est livré dès le démarrage.
