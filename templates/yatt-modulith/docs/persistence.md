# Persistance

**Français** | [English](en/persistence.md)

Tous les modules partagent une base PostgreSQL, accédée avec EF Core 10 et Npgsql. Chaque module y possède **son schéma**, **son `DbContext`**, **ses migrations**, **sa table d'historique des migrations** et **ses tables d'événements** (`outbox_messages`, `inbox_messages`). Il n'y a ni dépôt ni Unit of Work : les handlers d'un module injectent le `DbContext` de ce module.

| Module | `DbContext` | Schéma | Migrations |
| --- | --- | --- | --- |
| Catalog | [`CatalogDbContext`](../src/Modules/Catalog/Lab.Modules.Catalog/Persistence/CatalogDbContext.cs) | `catalog` | [`Persistence/Migrations`](../src/Modules/Catalog/Lab.Modules.Catalog/Persistence/Migrations) |
| Orders | [`OrdersDbContext`](../src/Modules/Orders/Lab.Modules.Orders/Persistence/OrdersDbContext.cs) | `orders` | [`Persistence/Migrations`](../src/Modules/Orders/Lab.Modules.Orders/Persistence/Migrations) |

## Enregistrement

Chaque module appelle `AddModuleDatabase<TContext>(configuration, Schema)` ([`ModuleDatabaseExtensions`](../src/Lab.Shared/Persistence/ModuleDatabaseExtensions.cs)) depuis sa méthode `Add<Nom>Module()`. Elle enregistre :

- le `DbContext` en scoped, avec la chaîne `ConnectionStrings:Database` et la table d'historique `<schéma>.__EFMigrationsHistory` ;
- un health check `database-<schéma>` qui conditionne la sonde `/health/ready` (voir [Observabilité](observability.md#sondes-de-santé)) ;
- l'application de ses migrations au démarrage en Development ;
- la livraison de son outbox (voir [Événements entre modules](integration-events.md)).

Le `DbContext` fixe son schéma avec `modelBuilder.HasDefaultSchema(<Nom>Module.Schema)` et ajoute ses tables d'événements avec `modelBuilder.ApplyIntegrationEventTables()`. Les tests d'architecture vérifient que chaque module a un seul `DbContext`, dans son schéma, avec son outbox et son inbox, et que deux modules ne partagent jamais un schéma.

**Reprise sur erreur transitoire.** `EnableRetryOnFailure()` rejoue automatiquement une opération qui échoue pour une raison passagère (connexion coupée, basculement de la base, timeout). Sans cela, une coupure d'une seconde devient une erreur 500. Conséquence : une transaction ouverte à la main doit passer par la stratégie d'exécution, pour être rejouée en entier (c'est ce que fait [`OutboxDispatcher`](../src/Lab.Shared/Events/OutboxDispatcher.cs)) :

```csharp
var strategy = db.Database.CreateExecutionStrategy();
await strategy.ExecuteAsync(async () =>
{
    await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
    // ... plusieurs SaveChangesAsync
    await transaction.CommitAsync(cancellationToken);
});
```

## Frontières des données

- Un module ne lit et n'écrit que dans son schéma.
- Aucune clé étrangère entre schémas : `orders.orders.ItemId` n'est pas liée à `catalog.items`.
- Quand un module a besoin de données d'un autre, il les demande par le contrat de ce module et en garde une copie si nécessaire (`Order.ItemTitle`), ou il réagit à ses événements (`Item.OrderedQuantity`).
- Un `SaveChangesAsync` ne concerne qu'un module. Pour qu'un changement dans un module ait un effet dans un autre, publiez un événement : il part dans la même transaction que le changement (voir [Événements entre modules](integration-events.md)).

Ces règles permettent de déplacer un jour un module dans sa propre base, ou son propre service, sans toucher aux autres.

## Lectures

- `AsNoTracking()` et projection directe vers la réponse avec `Select(...)`. `NotFoundException` si la ressource n'existe pas.
- **Listes paginées** : [`ListItems`](../src/Modules/Catalog/Lab.Modules.Catalog/Features/ListItems/ListItemsHandler.cs) lit une page à la fois et renvoie un [`PagedResponse<T>`](../src/Lab.Shared/Pagination/PagedResponse.cs) (`items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasNextPage`). Le validateur borne `pageSize` à [`Paging.MaxPageSize`](../src/Lab.Shared/Pagination/Paging.cs) (100).
- L'ordre d'une liste doit être total : `OrderByDescending(CreatedAt).ThenByDescending(Id)`. Sans clé de départage, deux lignes de même date peuvent changer de place entre deux pages.
- La pagination par offset (`Skip`/`Take`) suffit pour quelques milliers de pages. Au-delà, ou pour un défilement infini, passez à la pagination par curseur (`WHERE (CreatedAt, Id) < (@dernierCreatedAt, @dernierId)`).

## Écritures

- Chargez l'entité, modifiez-la par ses méthodes, puis un seul `SaveChangesAsync` à la fin du handler, ce qui est atomique.
- **Garantissez l'unicité en base aussi.** Deux requêtes simultanées peuvent passer la même vérification avant que l'une n'écrive. Un index unique (`HasIndex(...).IsUnique()`) tranche, et le handler traduit le refus en 409 avec `DbUpdateException.IsUniqueViolation()` ([`DbUpdateExceptionExtensions`](../src/Lab.Shared/Persistence/DbUpdateExceptionExtensions.cs)) :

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

Chaque module a ses propres migrations, dans son projet, et son propre historique. Un module évolue sans toucher aux migrations des autres.

### Faire évoluer le modèle d'un module

```bash
dotnet tool install --global dotnet-ef          # une fois
dotnet ef migrations add AddItemDescription \
  --project src/Modules/Catalog/Lab.Modules.Catalog \
  --startup-project src/Lab.Api \
  --context CatalogDbContext \
  --output-dir Persistence/Migrations
```

Relisez le fichier généré, puis committez-le avec le changement de modèle. Le test [`MigrationTests`](../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs) échoue si le modèle d'un module a changé sans migration (`HasPendingModelChanges`).

Les migrations sont du code généré : `.editorconfig` les marque `generated_code`, et les tests d'architecture les excluent de la règle « un module n'expose que sa classe `<Nom>Module` » (`dotnet ef` les génère publiques).

### Appliquer les migrations

| Environnement | Comment |
| --- | --- |
| Development | Automatiquement au démarrage, module par module : `MigrateModuleDatabasesAsync()` |
| Production | **Avant** le déploiement de la nouvelle version, par une étape dédiée du pipeline, une fois par `DbContext` |

En production, l'application ne migre pas elle-même au démarrage : plusieurs instances démarrant ensemble tenteraient la même migration, et le compte applicatif aurait besoin de droits de modification du schéma.

```bash
# Un exécutable autonome par module
dotnet ef migrations bundle --project src/Modules/Catalog/Lab.Modules.Catalog --startup-project src/Lab.Api \
  --context CatalogDbContext -o efbundle-catalog --self-contained -r linux-x64
./efbundle-catalog --connection "Host=...;Database=...;Username=migrator;Password=..."

# Ou un script SQL idempotent par module, relu puis exécuté par le pipeline
dotnet ef migrations script --idempotent --project src/Modules/Orders/Lab.Modules.Orders --startup-project src/Lab.Api \
  --context OrdersDbContext -o migrations-orders.sql
```

Écrivez des migrations compatibles avec la version précédente de l'application (ajouter une colonne nullable, la remplir, puis la rendre obligatoire dans une version suivante) : pendant un déploiement progressif, l'ancienne et la nouvelle version tournent ensemble sur le même schéma.
