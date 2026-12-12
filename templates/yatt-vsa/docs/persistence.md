# Persistance

**Français** | [English](en/persistence.md)

La base est PostgreSQL, accédée avec EF Core 10 et Npgsql. Il n'y a ni dépôt ni Unit of Work : chaque handler injecte [`AppDbContext`](../src/Lab.Api/Common/Persistence/AppDbContext.cs) et écrit les requêtes dont il a besoin.

## Enregistrement

`AddPersistence()` ([`PersistenceServiceCollectionExtensions`](../src/Lab.Api/Common/Persistence/PersistenceServiceCollectionExtensions.cs)) enregistre `AppDbContext` en scoped (une instance par requête HTTP) avec la chaîne `ConnectionStrings:Database`, et un health check `database` exposé sur `/health`.

## Lectures

- Utilisez `AsNoTracking()` : une requête ne modifie rien.
- Projetez directement vers la réponse avec `Select(...)` : seules les colonnes utiles sont lues, et l'entité ne sort pas de la slice.
- Levez `NotFoundException` quand la ressource n'existe pas.

```csharp
return await db.Items
        .AsNoTracking()
        .Where(item => item.Id == request.Id)
        .Select(item => new GetItemResponse(item.Id, item.Title, item.CreatedAt))
        .SingleOrDefaultAsync(cancellationToken)
    ?? throw new NotFoundException(nameof(Item), request.Id);
```

## Écritures

- Chargez l'entité suivie, modifiez-la par ses méthodes (les règles métier restent dans `Domain/`), puis appelez `SaveChangesAsync` **une seule fois** à la fin du handler.
- Vérifiez l'unicité ou l'existence dans le handler et levez `ConflictException` ou `NotFoundException`.
- Un seul `SaveChangesAsync` est déjà atomique : EF Core l'exécute dans une transaction.

## Transactions explicites

Quand un handler doit enregistrer plusieurs fois (par exemple pour obtenir une valeur générée par la base avant une seconde écriture), ouvrez une transaction :

```csharp
await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
// ... plusieurs SaveChangesAsync
await transaction.CommitAsync(cancellationToken);
```

Si le besoin devient fréquent, un `TransactionBehavior` dans `Common/Behaviors` peut entourer toutes les commandes.

## Modèle

Les configurations `IEntityTypeConfiguration<T>` vivent dans [`Common/Persistence/Configurations`](../src/Lab.Api/Common/Persistence/Configurations) et sont appliquées par `ApplyConfigurationsFromAssembly`. Les entités restent sans attribut EF Core.

## Migrations

En Development, [`DatabaseInitializer`](../src/Lab.Api/Common/Persistence/Initializers/DatabaseInitializer.cs) crée le schéma avec `EnsureCreated` pour que l'exemple tourne sans préparation. Pour passer aux migrations :

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/Lab.Api --output-dir Common/Persistence/Migrations
```

Puis, dans `Program.cs`, remplacez `EnsureDatabaseCreatedAsync()` par l'application des migrations au déploiement (script `dotnet ef migrations script --idempotent` ou bundle `dotnet ef migrations bundle`).
