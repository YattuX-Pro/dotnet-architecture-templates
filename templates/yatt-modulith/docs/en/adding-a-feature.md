# Adding a feature

[Français](../adding-a-feature.md) | **English**

## New slice in a module

A use case is a slice in the module that owns the data: `src/Modules/<Name>/Lab.Modules.<Name>/Features/<UseCase>/<UseCase>.cs`. For example, listing the orders of an item in the Orders module:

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

Every type is `internal`. Nothing else to wire: `AddModuleComponents()` finds the handler and the endpoint.

Tests: validator and entity rules in `tests/Lab.UnitTests/Modules/<Name>/`, the slice end to end in `tests/Lab.IntegrationTests/Modules/<Name>/`.

## Using another module

When a slice needs data from another module, it goes through that module's contract, never through its tables or internal types.

1. **In the module that owns the data**, add the method to the contract (`Lab.Modules.Catalog.Contracts/ICatalogApi.cs`) with a dedicated DTO, then implement it in `PublicApi/CatalogApi.cs` with a read-only query.
2. **In the consuming module**, reference the Contracts project (`<ProjectReference>` to `Lab.Modules.Catalog.Contracts.csproj`) and inject the interface into the handler, as `PlaceOrderHandler` does with `ICatalogApi`.
3. Keep in the consuming module a copy of the data it needs later (for example the item title on the order).

Never reference `Lab.Modules.Catalog` from another module: the `Un_module_ne_reference_que_les_Contracts_des_autres_modules` test fails the build.

## New module

Example: a `Shipping` module.

1. **Projects**: create `src/Modules/Shipping/Lab.Modules.Shipping/Lab.Modules.Shipping.csproj` modeled on `Lab.Modules.Orders.csproj` (reference to `Lab.Shared`, `FrameworkReference` to `Microsoft.AspNetCore.App`, `InternalsVisibleTo` for the three test projects). Create `Lab.Modules.Shipping.Contracts` only when another module needs it.
2. **Entry point**: `ShippingModule.cs`, the only public type, with `public const string Schema = "shipping";` and `AddShippingModule()` calling `AddModuleDatabase<ShippingDbContext>(configuration, Schema)` and `AddModuleComponents(typeof(ShippingModule).Assembly)`.
3. **Data**: `Persistence/ShippingDbContext.cs` (internal) with `modelBuilder.HasDefaultSchema(ShippingModule.Schema)`, and its configurations in `Persistence/Configurations/`.
4. **Domain and slices**: `Domain/` for entities, `Features/<UseCase>/` for use cases.
5. **Host**: reference the project from `src/Lab.Api/Lab.Api.csproj` and add `builder.Services.AddShippingModule(builder.Configuration);` to `Program.cs`.
6. **Solution and tests**: add the projects to `Lab.slnx`, and the module to the references of `Lab.UnitTests` if you write unit tests for it.

The architecture tests discover the new module from the host's references and apply every rule to it.
