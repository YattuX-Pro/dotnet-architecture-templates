# Persistance

**Français** | [English](en/persistence.md)

La base est PostgreSQL, accédée avec EF Core 10 et Npgsql. Il n'y a ni dépôt ni Unit of Work : chaque handler injecte [`AppDbContext`](../src/Lab.Api/Common/Persistence/AppDbContext.cs) et écrit les requêtes dont il a besoin.

## Enregistrement

`AddPersistence()` ([`PersistenceServiceCollectionExtensions`](../src/Lab.Api/Common/Persistence/PersistenceServiceCollectionExtensions.cs)) enregistre `AppDbContext` en scoped (une instance par requête HTTP) avec la chaîne `ConnectionStrings:Database`, et un health check `database` qui conditionne la sonde `/health/ready` (voir [Observabilité](observability.md#sondes-de-santé)).

**Reprise sur erreur transitoire.** `EnableRetryOnFailure()` rejoue automatiquement une opération qui échoue pour une raison passagère (connexion coupée, basculement de la base, timeout). Sans cela, une coupure d'une seconde devient une erreur 500 pour le client. Conséquence : une transaction ouverte à la main doit passer par la stratégie d'exécution, pour être rejouée en entier :

```csharp
var strategy = db.Database.CreateExecutionStrategy();
await strategy.ExecuteAsync(async () =>
{
    await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
    // ... plusieurs SaveChangesAsync
    await transaction.CommitAsync(cancellationToken);
});
```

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
- **Garantissez l'unicité en base aussi.** Deux requêtes simultanées peuvent passer la même vérification avant que l'une n'écrive. Un index unique (`HasIndex(...).IsUnique()`) tranche, et le handler traduit le refus en 409 avec `DbUpdateException.IsUniqueViolation()` ([`DbUpdateExceptionExtensions`](../src/Lab.Api/Common/Persistence/DbUpdateExceptionExtensions.cs)) :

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
- Un seul `SaveChangesAsync` est déjà atomique : EF Core l'exécute dans une transaction.

## Transactions explicites

Quand un handler doit enregistrer plusieurs fois (par exemple pour obtenir une valeur générée par la base avant une seconde écriture), ouvrez une transaction dans la stratégie d'exécution, comme montré dans [Enregistrement](#enregistrement).

Si le besoin devient fréquent, un `TransactionBehavior` dans `Common/Behaviors` peut entourer toutes les commandes.

## Modèle

Les configurations `IEntityTypeConfiguration<T>` vivent dans [`Common/Persistence/Configurations`](../src/Lab.Api/Common/Persistence/Configurations) et sont appliquées par `ApplyConfigurationsFromAssembly`. Les entités restent sans attribut EF Core.

## Lectures paginées

Une liste ne renvoie jamais toute la table : [`ListItems`](../src/Lab.Api/Features/Items/ListItems/ListItemsHandler.cs) lit une page à la fois et renvoie un [`PagedResponse<T>`](../src/Lab.Api/Common/Pagination/PagedResponse.cs) (`items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasNextPage`). Le validateur borne `pageSize` à [`Paging.MaxPageSize`](../src/Lab.Api/Common/Pagination/Paging.cs) (100).

- **Ordre total obligatoire** : `OrderByDescending(CreatedAt).ThenByDescending(Id)`. Sans clé de départage, deux lignes de même date peuvent changer de place entre deux pages.
- **Pagination par offset** (`Skip`/`Take`) : simple et suffisante pour quelques milliers de pages. Pour de très grandes tables ou un défilement infini, passez à la pagination par curseur (`WHERE (CreatedAt, Id) < (@dernierCreatedAt, @dernierId)`), dont le coût ne dépend pas de la profondeur de la page.

## Migrations

Le schéma est décrit par les migrations EF Core de [`Common/Persistence/Migrations`](../src/Lab.Api/Common/Persistence/Migrations), versionnées avec le code. La migration `InitialCreate` crée la table `items` et son index unique.

### Faire évoluer le modèle

```bash
dotnet tool install --global dotnet-ef          # une fois
# 1. modifiez l'entité ou sa configuration
# 2. générez la migration
dotnet ef migrations add AddItemDescription --project src/Lab.Api --output-dir Common/Persistence/Migrations
# 3. relisez le fichier généré, puis committez-le avec le changement de modèle
```

Le test [`MigrationTests`](../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs) échoue si le modèle a changé sans migration (`HasPendingModelChanges`) : un oubli ne passe pas la CI.

Les fichiers de migration sont du code généré : ne les reformatez pas à la main. `.editorconfig` les marque `generated_code` pour que `dotnet format` et les analyseurs les ignorent.

### Appliquer les migrations

| Environnement | Comment |
| --- | --- |
| Development | Automatiquement au démarrage : [`DatabaseInitializer.MigrateDatabaseAsync`](../src/Lab.Api/Common/Persistence/Initializers/DatabaseInitializer.cs) |
| Production | **Avant** le déploiement de la nouvelle version, par une étape dédiée du pipeline |

En production, l'application ne migre pas elle-même au démarrage : plusieurs instances démarrant ensemble tenteraient la même migration, et le compte applicatif aurait besoin de droits de modification du schéma. Deux options :

```bash
# Un exécutable autonome qui applique les migrations en attente
dotnet ef migrations bundle --project src/Lab.Api -o efbundle --self-contained -r linux-x64
./efbundle --connection "Host=...;Database=...;Username=migrator;Password=..."

# Ou un script SQL idempotent, relu puis exécuté par un DBA ou le pipeline
dotnet ef migrations script --idempotent --project src/Lab.Api -o migrations.sql
```

Écrivez des migrations compatibles avec la version précédente de l'application (ajouter une colonne nullable, puis la remplir, puis la rendre obligatoire dans une version suivante) : pendant un déploiement progressif, l'ancienne et la nouvelle version tournent en même temps sur le même schéma.
