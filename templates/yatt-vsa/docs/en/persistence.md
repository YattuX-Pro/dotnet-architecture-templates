# Persistence

[Français](../persistence.md) | **English**

The database is PostgreSQL, accessed with EF Core 10 and Npgsql. There are no repositories and no Unit of Work: each handler injects [`AppDbContext`](../../src/Lab.Api/Common/Persistence/AppDbContext.cs) and writes the queries it needs.

## Registration

`AddPersistence()` ([`PersistenceServiceCollectionExtensions`](../../src/Lab.Api/Common/Persistence/PersistenceServiceCollectionExtensions.cs)) registers `AppDbContext` as scoped (one instance per HTTP request) with the `ConnectionStrings:Database` connection string, and a `database` health check exposed on `/health`.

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
- A single `SaveChangesAsync` is already atomic: EF Core runs it in a transaction.

## Explicit transactions

When a handler must save several times (for example to obtain a database-generated value before a second write), open a transaction:

```csharp
await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
// ... several SaveChangesAsync calls
await transaction.CommitAsync(cancellationToken);
```

If this becomes frequent, a `TransactionBehavior` in `Common/Behaviors` can wrap every command.

## Model

`IEntityTypeConfiguration<T>` classes live in [`Common/Persistence/Configurations`](../../src/Lab.Api/Common/Persistence/Configurations) and are applied by `ApplyConfigurationsFromAssembly`. Entities carry no EF Core attributes.

## Migrations

In Development, [`DatabaseInitializer`](../../src/Lab.Api/Common/Persistence/Initializers/DatabaseInitializer.cs) creates the schema with `EnsureCreated` so the sample runs without setup. To switch to migrations:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/Lab.Api --output-dir Common/Persistence/Migrations
```

Then, in `Program.cs`, replace `EnsureDatabaseCreatedAsync()` with applying migrations at deployment time (`dotnet ef migrations script --idempotent` or `dotnet ef migrations bundle`).
