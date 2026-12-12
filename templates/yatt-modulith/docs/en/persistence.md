# Persistence

[Français](../persistence.md) | **English**

All modules share one PostgreSQL database, accessed with EF Core 10 and Npgsql. Each module owns **its schema**, **its `DbContext`** and **its migrations history table** in it. There are no repositories and no Unit of Work: a module's handlers inject that module's `DbContext`.

| Module | `DbContext` | Schema |
| --- | --- | --- |
| Catalog | [`CatalogDbContext`](../../src/Modules/Catalog/Lab.Modules.Catalog/Persistence/CatalogDbContext.cs) | `catalog` |
| Orders | [`OrdersDbContext`](../../src/Modules/Orders/Lab.Modules.Orders/Persistence/OrdersDbContext.cs) | `orders` |

## Registration

Each module calls `AddModuleDatabase<TContext>(configuration, Schema)` ([`ModuleDatabaseExtensions`](../../src/Lab.Shared/Persistence/ModuleDatabaseExtensions.cs)) from its `Add<Name>Module()` method. It registers the `DbContext` as scoped with the `ConnectionStrings:Database` connection string, the `<schema>.__EFMigrationsHistory` table and a `database-<schema>` health check exposed on `/health`.

The `DbContext` sets its schema with `modelBuilder.HasDefaultSchema(<Name>Module.Schema)`. The architecture tests check that each module has exactly one `DbContext`, in its schema, and that no two modules share a schema.

## Data boundaries

- A module reads and writes only in its own schema.
- No foreign keys across schemas: `orders.orders.ItemId` is not linked to `catalog.items`.
- When a module needs another module's data, it asks through that module's contract and keeps a copy if needed (`Order.ItemTitle`).

These rules make it possible to move a module to its own database, or its own service, without touching the others.

## Reads and writes

- Reads: `AsNoTracking()` and a direct projection to the response with `Select(...)`. `NotFoundException` when the resource does not exist.
- Writes: load the entity, change it through its methods, then a single `SaveChangesAsync` at the end of the handler, which is atomic.
- A `SaveChangesAsync` covers one module only. An operation that changes two modules is not atomic: use integration events with an outbox when that need appears.

## Schema creation in development

In Development, `InitializeModuleDatabasesAsync()` runs each module's initializer ([`ModuleDatabaseInitializer`](../../src/Lab.Shared/Persistence/ModuleDatabaseInitializer.cs)). `EnsureCreated` does not fit here: it creates nothing as soon as the database contains a table, so only the first module would be created. The initializer creates a module's tables only when its schema does not exist.

## Migrations

To switch to migrations, create them module by module:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate \
  --project src/Modules/Catalog/Lab.Modules.Catalog \
  --startup-project src/Lab.Api \
  --context CatalogDbContext \
  --output-dir Persistence/Migrations
```

Repeat for each module, then remove the call to `InitializeModuleDatabasesAsync()` from `Program.cs` and apply migrations at deployment time (`dotnet ef migrations script --idempotent` or `dotnet ef migrations bundle`, once per `DbContext`). Each module keeps its history in `<schema>.__EFMigrationsHistory`.
