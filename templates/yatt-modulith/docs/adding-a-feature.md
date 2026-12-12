# Ajouter une feature

**Français** | [English](en/adding-a-feature.md)

## Nouvelle slice dans un module

Un cas d'utilisation, c'est une slice dans le module qui possède les données : `src/Modules/<Nom>/Lab.Modules.<Nom>/Features/<Cas>/<Cas>.cs`. Exemple, lister les commandes d'un article dans le module Orders :

```csharp
using Lab.Modules.Orders.Persistence;
using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed record ListItemOrdersQuery(Guid ItemId) : IRequest<ListItemOrdersResponse>;

internal sealed record ListItemOrdersResponse(IReadOnlyList<ItemOrder> Orders);

internal sealed record ItemOrder(Guid Id, int Quantity, DateTimeOffset PlacedAt);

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

Tests : validateur et règles de l'entité dans `tests/Lab.UnitTests/Modules/<Nom>/`, slice de bout en bout dans `tests/Lab.IntegrationTests/Modules/<Nom>/`.

## Utiliser un autre module

Quand une slice a besoin de données d'un autre module, elle passe par le contrat de ce module, jamais par ses tables ou ses types internes.

1. **Dans le module qui possède les données**, ajoutez la méthode au contrat (`Lab.Modules.Catalog.Contracts/ICatalogApi.cs`) avec un DTO dédié, puis implémentez-la dans `PublicApi/CatalogApi.cs` avec une requête en lecture seule.
2. **Dans le module qui consomme**, référencez le projet Contracts (`<ProjectReference>` vers `Lab.Modules.Catalog.Contracts.csproj`) et injectez l'interface dans le handler, comme `PlaceOrderHandler` avec `ICatalogApi`.
3. Gardez dans le module consommateur une copie des données dont il a besoin plus tard (par exemple le titre de l'article sur la commande).

Ne référencez jamais `Lab.Modules.Catalog` depuis un autre module : le test `Un_module_ne_reference_que_les_Contracts_des_autres_modules` fait échouer le build.

## Nouveau module

Exemple : un module `Shipping`.

1. **Projets** : créez `src/Modules/Shipping/Lab.Modules.Shipping/Lab.Modules.Shipping.csproj` sur le modèle de `Lab.Modules.Orders.csproj` (référence à `Lab.Shared`, `FrameworkReference` vers `Microsoft.AspNetCore.App`, `InternalsVisibleTo` pour les trois projets de tests). Créez `Lab.Modules.Shipping.Contracts` seulement quand un autre module en a besoin.
2. **Point d'entrée** : `ShippingModule.cs`, seul type public, avec `public const string Schema = "shipping";` et `AddShippingModule()` qui appelle `AddModuleDatabase<ShippingDbContext>(configuration, Schema)` et `AddModuleComponents(typeof(ShippingModule).Assembly)`.
3. **Données** : `Persistence/ShippingDbContext.cs` (internal) avec `modelBuilder.HasDefaultSchema(ShippingModule.Schema)`, et ses configurations dans `Persistence/Configurations/`.
4. **Domaine et slices** : `Domain/` pour les entités, `Features/<Cas>/` pour les cas d'utilisation.
5. **Hôte** : référencez le projet depuis `src/Lab.Api/Lab.Api.csproj` et ajoutez `builder.Services.AddShippingModule(builder.Configuration);` dans `Program.cs`.
6. **Solution et tests** : ajoutez les projets à `Lab.slnx`, et le module aux références de `Lab.UnitTests` si vous écrivez des tests unitaires pour lui.

Les tests d'architecture découvrent le nouveau module à partir des références de l'hôte et lui appliquent toutes les règles.
