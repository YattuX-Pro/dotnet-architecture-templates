# Persistence

[Français](../persistence.md) | **English**

The database is PostgreSQL, accessed with EF Core 10 and Npgsql. There are no repositories and no Unit of Work: each handler injects [`AppDbContext`](../../src/Lab.Api/Common/Persistence/AppDbContext.cs) and writes the queries it needs.

## Registration

`AddPersistence()` ([`PersistenceServiceCollectionExtensions`](../../src/Lab.Api/Common/Persistence/PersistenceServiceCollectionExtensions.cs)) registers `AppDbContext` as scoped (one instance per HTTP request) with the `ConnectionStrings:Database` connection string, and a `database` health check that drives the `/health/ready` probe (see [Observability](observability.md#health-probes)).

**Retry on transient errors.** `EnableRetryOnFailure()` automatically replays an operation that fails for a passing reason (dropped connection, database failover, timeout). Without it, a one-second outage becomes a 500 for the client. Consequence: a transaction opened by hand must go through the execution strategy, so it is replayed as a whole:

```csharp
var strategy = db.Database.CreateExecutionStrategy();
await strategy.ExecuteAsync(async () =>
{
    await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
    // ... several SaveChangesAsync calls
    await transaction.CommitAsync(cancellationToken);
});
```

## Reads

- Use `AsNoTracking()`: a query changes nothing.
- Project straight to the response with `Select(...)`: only the needed columns are read, and the entity does not leave the slice.
- Throw `NotFoundException` when the resource does not exist.

```csharp
return await db.Items
        .AsNoTracking()
        .Where(item => item.Id == request.Id)
        .Select(item => new GetItemResponse(item.Id, item.Title, item.CreatedAt))
        .SingleOrDefaultAsync(cancellationToken)
    ?? throw new NotFoundException(nameof(Item), request.Id);
```

## Writes

- Load the tracked entity, change it through its methods (business rules stay in `Domain/`), then call `SaveChangesAsync` **once** at the end of the handler.
- Check uniqueness or existence in the handler and throw `ConflictException` or `NotFoundException`.
- **Enforce uniqueness in the database too.** Two concurrent requests can pass the same check before either writes. A unique index (`HasIndex(...).IsUnique()`) settles it, and the handler maps the rejection to 409 with `DbUpdateException.IsUniqueViolation()` ([`DbUpdateExceptionExtensions`](../../src/Lab.Api/Common/Persistence/DbUpdateExceptionExtensions.cs)):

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
- A single `SaveChangesAsync` is already atomic: EF Core runs it in a transaction.

## Explicit transactions

When a handler must save several times (for example to obtain a database-generated value before a second write), open a transaction inside the execution strategy, as shown in [Registration](#registration).

If this becomes frequent, a `TransactionBehavior` in `Common/Behaviors` can wrap every command.

## Model

`IEntityTypeConfiguration<T>` classes live in [`Common/Persistence/Configurations`](../../src/Lab.Api/Common/Persistence/Configurations) and are applied by `ApplyConfigurationsFromAssembly`. Entities carry no EF Core attributes.

## Paged reads

A list never returns the whole table: [`ListItems`](../../src/Lab.Api/Features/Items/ListItems/ListItemsHandler.cs) reads one page at a time and returns a [`PagedResponse<T>`](../../src/Lab.Api/Common/Pagination/PagedResponse.cs) (`items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasNextPage`). The validator caps `pageSize` at [`Paging.MaxPageSize`](../../src/Lab.Api/Common/Pagination/Paging.cs) (100).

- **A total order is required**: `OrderByDescending(CreatedAt).ThenByDescending(Id)`. Without a tie-breaker, two rows with the same date can swap places between pages.
- **Offset paging** (`Skip`/`Take`): simple and enough for a few thousand pages. For very large tables or infinite scrolling, switch to cursor paging (`WHERE (CreatedAt, Id) < (@lastCreatedAt, @lastId)`), whose cost does not depend on page depth.

## Migrations

The schema is described by the EF Core migrations in [`Common/Persistence/Migrations`](../../src/Lab.Api/Common/Persistence/Migrations), versioned with the code. The `InitialCreate` migration creates the `items` table and its unique index.

### Changing the model

```bash
dotnet tool install --global dotnet-ef          # once
# 1. change the entity or its configuration
# 2. generate the migration
dotnet ef migrations add AddItemDescription --project src/Lab.Api --output-dir Common/Persistence/Migrations
# 3. review the generated file, then commit it with the model change
```

The [`MigrationTests`](../../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs) test fails when the model changed without a migration (`HasPendingModelChanges`): a forgotten migration does not pass CI.

Migration files are generated code: do not reformat them by hand. `.editorconfig` marks them as `generated_code` so `dotnet format` and the analyzers skip them.

### Applying migrations

| Environment | How |
| --- | --- |
| Development | Automatically at startup: [`DatabaseInitializer.MigrateDatabaseAsync`](../../src/Lab.Api/Common/Persistence/Initializers/DatabaseInitializer.cs) |
| Production | **Before** the new version is deployed, in a dedicated pipeline step |

In production the application does not migrate itself at startup: several instances starting together would attempt the same migration, and the application account would need schema-change rights. Two options:

```bash
# A standalone executable that applies pending migrations
dotnet ef migrations bundle --project src/Lab.Api -o efbundle --self-contained -r linux-x64
./efbundle --connection "Host=...;Database=...;Username=migrator;Password=..."

# Or an idempotent SQL script, reviewed then run by a DBA or the pipeline
dotnet ef migrations script --idempotent --project src/Lab.Api -o migrations.sql
```

Write migrations that are compatible with the previous version of the application (add a nullable column, then fill it, then make it required in a later release): during a rolling deployment, the old and new versions run side by side on the same schema.
