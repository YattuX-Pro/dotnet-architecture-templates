# Adding a feature

[Français](../adding-a-feature.md) | **English**

## New slice in a module

A use case is a slice in the module that owns the data: the `src/Modules/<Name>/Lab.Modules.<Name>/Features/<UseCase>/` folder, with one file per type (CQRS pattern). For example, listing the orders of an item in the Orders module, in `Features/ListItemOrders/`:

`ListItemOrdersQuery.cs`, the query:

```csharp
using Lab.Shared.Messaging;

namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed record ListItemOrdersQuery(Guid ItemId) : IRequest<ListItemOrdersResponse>;
```

`ListItemOrdersResponse.cs`, the returned DTO:

```csharp
namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed record ListItemOrdersResponse(IReadOnlyList<ItemOrder> Orders);
```

`ItemOrder.cs`, a row DTO:

```csharp
namespace Lab.Modules.Orders.Features.ListItemOrders;

internal sealed record ItemOrder(Guid Id, int Quantity, DateTimeOffset PlacedAt);
```

`ListItemOrdersHandler.cs`, the use case:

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

`ListItemOrdersEndpoint.cs`, the HTTP route:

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
Every type is `internal`. Nothing else to wire: `AddModuleComponents()` finds the handler and the endpoint.

A list that can grow without bound must be paged: use [`ListItems`](../../src/Modules/Catalog/Lab.Modules.Catalog/Features/ListItems/ListItemsHandler.cs) as the model (`page`, `pageSize` capped at `Paging.MaxPageSize`, `PagedResponse<T>`, total order).

### A write slice

A slice that creates, changes or deletes data adds three things to its endpoint and handler:

```csharp
app.MapPost("/orders", async (PlaceOrderCommand command, ISender sender, CancellationToken cancellationToken) =>
    {
        var order = await sender.SendAsync(command, cancellationToken);
        return TypedResults.Created($"/orders/{order.Id}", order);
    })
    .WithName("PlaceOrder")
    .WithTags("Orders")
    .RequireAuthorization(OrdersPermissions.Write)     // 1. the module's permission
    .ProducesValidationProblem()                       // 2. the possible errors, for OpenAPI
    .ProducesProblem(StatusCodes.Status400BadRequest);
```

1. **A module permission**: `RequireAuthorization(<Name>Permissions.Write)`. The [`EndpointSecurityConventionTests`](../../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) test fails when a `POST`, `PUT`, `PATCH` or `DELETE` endpoint requires no authorization. A new permission is declared in `<Name>Permissions` and registered in `Add<Name>Module()` with `AddScopePolicy`. See [Security](security.md).
2. **Error responses**: `ProducesValidationProblem()`, `ProducesProblem(404)`, `ProducesProblem(409)` as needed, so the OpenAPI document describes them.
3. **Uniqueness in the database**: when a value must be unique, add a unique index and map `DbUpdateException.IsUniqueViolation()` to `ConflictException`. See [Persistence › Writes](persistence.md#writes).

When the model change touches the database, add a migration to the module (see [Persistence › Migrations](persistence.md#migrations)).

Tests: validator and entity rules in `tests/Lab.UnitTests/Modules/<Name>/`, the slice end to end in `tests/Lab.IntegrationTests/Modules/<Name>/`.

## Using another module

When a slice needs data from another module, it goes through that module's contract, never through its tables or internal types.

1. **In the module that owns the data**, add the method to the contract (`Lab.Modules.Catalog.Contracts/ICatalogApi.cs`) with a dedicated DTO, then implement it in `PublicApi/CatalogApi.cs` with a read-only query.
2. **In the consuming module**, reference the Contracts project (`<ProjectReference>` to `Lab.Modules.Catalog.Contracts.csproj`) and inject the interface into the handler, as `PlaceOrderHandler` does with `ICatalogApi`.
3. Keep in the consuming module a copy of the data it needs later (for example the item title on the order).

Never reference `Lab.Modules.Catalog` from another module: the `Un_module_ne_reference_que_les_Contracts_des_autres_modules` test fails the build.

## Notifying other modules

When a fact in one module must have an effect in another, without the first waiting for or knowing the second, publish an integration event:

1. **The publishing module** defines `<Fact>IntegrationEvent` (an immutable record) in its Contracts project, and adds it with `db.AddIntegrationEvent(...)` before its `SaveChangesAsync`.
2. **The subscribing module** references that Contracts project and adds a handler in `IntegrationEvents/` that derives from `IdempotentIntegrationEventHandler<TEvent, TContext>`.

The effect arrives shortly after the response (eventual consistency), once even if the event is delivered twice. Full guide and example: [Integration events](integration-events.md#adding-an-event).

## New module

Example: a `Shipping` module.

1. **Projects**: create `src/Modules/Shipping/Lab.Modules.Shipping/Lab.Modules.Shipping.csproj` modeled on `Lab.Modules.Orders.csproj` (reference to `Lab.Shared`, `FrameworkReference` to `Microsoft.AspNetCore.App`, `InternalsVisibleTo` for the three test projects). Create `Lab.Modules.Shipping.Contracts` only when another module needs it.
2. **Entry point**: `ShippingModule.cs`, the only public type, with `public const string Schema = "shipping";` and `AddShippingModule()` calling `AddModuleDatabase<ShippingDbContext>(configuration, Schema)`, `AddModuleComponents(typeof(ShippingModule).Assembly)` and `AddAuthorizationBuilder().AddScopePolicy(ShippingPermissions.Write)`.
3. **Permissions**: `ShippingPermissions.cs` (internal) with `public const string Write = "shipping:write";`.
4. **Data**: `Persistence/ShippingDbContext.cs` (internal) with `modelBuilder.HasDefaultSchema(ShippingModule.Schema)` and `modelBuilder.ApplyIntegrationEventTables()`, and its configurations in `Persistence/Configurations/`.
5. **Domain and slices**: `Domain/` for entities, `Features/<UseCase>/` for use cases.
6. **First migration**:

   ```bash
   dotnet ef migrations add InitialCreate --project src/Modules/Shipping/Lab.Modules.Shipping \
     --startup-project src/Lab.Api --context ShippingDbContext --output-dir Persistence/Migrations
   ```

7. **Host**: reference the project from `src/Lab.Api/Lab.Api.csproj` and add `builder.Services.AddShippingModule(builder.Configuration);` to `Program.cs`.
8. **Solution and tests**: add the projects to `Lab.slnx`, the module to the references of `Lab.UnitTests` if you write unit tests for it, and its `DbContext` to the cases of [`MigrationTests`](../../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs).

The architecture tests discover the new module from the host's references and apply every rule to it: one `DbContext` in its schema, outbox and inbox present, migrations in the right place, no public type besides `<Name>Module`. The `/health/ready` probe includes its database automatically, and its outbox is delivered from startup.
