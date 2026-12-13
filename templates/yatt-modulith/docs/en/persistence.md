# Persistence

[Français](../persistence.md) | **English**

All modules share one PostgreSQL database, accessed with EF Core 10 and Npgsql. Each module owns **its schema**, **its `DbContext`**, **its migrations**, **its migrations history table** and **its event tables** (`outbox_messages`, `inbox_messages`). There are no repositories and no Unit of Work: a module's handlers inject that module's `DbContext`.

| Module | `DbContext` | Schema | Migrations |
| --- | --- | --- | --- |
| Catalog | [`CatalogDbContext`](../../src/Modules/Catalog/Lab.Modules.Catalog/Persistence/CatalogDbContext.cs) | `catalog` | [`Persistence/Migrations`](../../src/Modules/Catalog/Lab.Modules.Catalog/Persistence/Migrations) |
| Orders | [`OrdersDbContext`](../../src/Modules/Orders/Lab.Modules.Orders/Persistence/OrdersDbContext.cs) | `orders` | [`Persistence/Migrations`](../../src/Modules/Orders/Lab.Modules.Orders/Persistence/Migrations) |

## Registration

Each module calls `AddModuleDatabase<TContext>(configuration, Schema)` ([`ModuleDatabaseExtensions`](../../src/Lab.Shared/Persistence/ModuleDatabaseExtensions.cs)) from its `Add<Name>Module()` method. It registers:

- the `DbContext` as scoped, with the `ConnectionStrings:Database` connection string and the `<schema>.__EFMigrationsHistory` history table;
- a `database-<schema>` health check that gates the `/health/ready` probe (see [Observability](observability.md#health-probes));
- applying its migrations at startup in Development;
- delivery of its outbox (see [Integration events](integration-events.md)).

The `DbContext` sets its schema with `modelBuilder.HasDefaultSchema(<Name>Module.Schema)` and adds its event tables with `modelBuilder.ApplyIntegrationEventTables()`. The architecture tests check that each module has exactly one `DbContext`, in its schema, with its outbox and inbox, and that no two modules share a schema.

**Retry on transient failures.** `EnableRetryOnFailure()` automatically replays an operation that fails for a transient reason (dropped connection, database failover, timeout). Without it, a one-second outage becomes a 500 error. Consequence: a transaction opened by hand must go through the execution strategy so it is replayed as a whole (this is what [`OutboxDispatcher`](../../src/Lab.Shared/Events/OutboxDispatcher.cs) does):

```csharp
var strategy = db.Database.CreateExecutionStrategy();
await strategy.ExecuteAsync(async () =>
{
    await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
    // ... several SaveChangesAsync calls
    await transaction.CommitAsync(cancellationToken);
});
```

## Data boundaries

- A module reads and writes only in its own schema.
- No foreign keys across schemas: `orders.orders.ItemId` is not linked to `catalog.items`.
- When a module needs another module's data, it asks through that module's contract and keeps a copy if needed (`Order.ItemTitle`), or it reacts to its events (`Item.OrderedQuantity`).
- A `SaveChangesAsync` covers one module only. For a change in one module to have an effect in another, publish an event: it is written in the same transaction as the change (see [Integration events](integration-events.md)).

These rules make it possible to move a module to its own database, or its own service, without touching the others.

## Reads

- `AsNoTracking()` and a direct projection to the response with `Select(...)`. `NotFoundException` when the resource does not exist.
- **Paged lists**: [`ListItems`](../../src/Modules/Catalog/Lab.Modules.Catalog/Features/ListItems/ListItemsHandler.cs) reads one page at a time and returns a [`PagedResponse<T>`](../../src/Lab.Shared/Pagination/PagedResponse.cs) (`items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasNextPage`). The validator caps `pageSize` at [`Paging.MaxPageSize`](../../src/Lab.Shared/Pagination/Paging.cs) (100).
- A list order must be total: `OrderByDescending(CreatedAt).ThenByDescending(Id)`. Without a tie-breaker, two rows with the same date can swap places between pages.
- Offset paging (`Skip`/`Take`) is fine for a few thousand pages. Beyond that, or for infinite scrolling, switch to cursor paging (`WHERE (CreatedAt, Id) < (@lastCreatedAt, @lastId)`).

## Writes

- Load the entity, change it through its methods, then a single `SaveChangesAsync` at the end of the handler, which is atomic.
- **Enforce uniqueness in the database too.** Two concurrent requests can pass the same check before either writes. A unique index (`HasIndex(...).IsUnique()`) settles it, and the handler maps the rejection to a 409 with `DbUpdateException.IsUniqueViolation()` ([`DbUpdateExceptionExtensions`](../../src/Lab.Shared/Persistence/DbUpdateExceptionExtensions.cs)):

```csharp
try
{
    await db.SaveChangesAsync(cancellationToken);
}
catch (DbUpdateException exception) when (exception.IsUniqueViolation())
{
    throw new ConflictException($"Un élément porte déjà le titre « {item.Title} ».");
}
```

## Migrations

Each module has its own migrations, in its own project, and its own history. A module evolves without touching the other modules' migrations.

### Changing a module's model

```bash
dotnet tool install --global dotnet-ef          # once
dotnet ef migrations add AddItemDescription \
  --project src/Modules/Catalog/Lab.Modules.Catalog \
  --startup-project src/Lab.Api \
  --context CatalogDbContext \
  --output-dir Persistence/Migrations
```

Review the generated file, then commit it with the model change. The [`MigrationTests`](../../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs) test fails when a module's model changed without a migration (`HasPendingModelChanges`).

Migrations are generated code: `.editorconfig` marks them `generated_code`, and the architecture tests exclude them from the "a module exposes only its `<Name>Module` class" rule (`dotnet ef` generates them as public).

### Applying migrations

| Environment | How |
| --- | --- |
| Development | Automatically at startup, module by module: `MigrateModuleDatabasesAsync()` |
| Production | **Before** the new version is deployed, by a dedicated pipeline step, once per `DbContext` |

In production the application does not migrate itself at startup: several instances starting together would attempt the same migration, and the application account would need schema change permissions.

```bash
# One self-contained executable per module
dotnet ef migrations bundle --project src/Modules/Catalog/Lab.Modules.Catalog --startup-project src/Lab.Api \
  --context CatalogDbContext -o efbundle-catalog --self-contained -r linux-x64
./efbundle-catalog --connection "Host=...;Database=...;Username=migrator;Password=..."

# Or one idempotent SQL script per module, reviewed then run by the pipeline
dotnet ef migrations script --idempotent --project src/Modules/Orders/Lab.Modules.Orders --startup-project src/Lab.Api \
  --context OrdersDbContext -o migrations-orders.sql
```

Write migrations that stay compatible with the previous version of the application (add a nullable column, fill it, then make it required in a later version): during a rolling deployment, the old and new versions run side by side on the same schema.
