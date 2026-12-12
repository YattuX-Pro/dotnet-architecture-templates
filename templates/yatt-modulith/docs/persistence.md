# Persistance

**Français** | [English](en/persistence.md)

Tous les modules partagent une base PostgreSQL, accédée avec EF Core 10 et Npgsql. Chaque module y possède **son schéma**, **son `DbContext`** et **sa table d'historique des migrations**. Il n'y a ni dépôt ni Unit of Work : les handlers d'un module injectent le `DbContext` de ce module.

| Module | `DbContext` | Schéma |
| --- | --- | --- |
| Catalog | [`CatalogDbContext`](../src/Modules/Catalog/Lab.Modules.Catalog/Persistence/CatalogDbContext.cs) | `catalog` |
| Orders | [`OrdersDbContext`](../src/Modules/Orders/Lab.Modules.Orders/Persistence/OrdersDbContext.cs) | `orders` |

## Enregistrement

Chaque module appelle `AddModuleDatabase<TContext>(configuration, Schema)` ([`ModuleDatabaseExtensions`](../src/Lab.Shared/Persistence/ModuleDatabaseExtensions.cs)) depuis sa méthode `Add<Nom>Module()`. Elle enregistre le `DbContext` en scoped avec la chaîne `ConnectionStrings:Database`, la table `<schéma>.__EFMigrationsHistory` et un health check `database-<schéma>` exposé sur `/health`.

Le `DbContext` fixe son schéma avec `modelBuilder.HasDefaultSchema(<Nom>Module.Schema)`. Les tests d'architecture vérifient que chaque module a un seul `DbContext`, dans son schéma, et que deux modules ne partagent jamais un schéma.

## Frontières des données

- Un module ne lit et n'écrit que dans son schéma.
- Aucune clé étrangère entre schémas : `orders.orders.ItemId` n'est pas liée à `catalog.items`.
- Quand un module a besoin de données d'un autre, il les demande par le contrat de ce module et en garde une copie si nécessaire (`Order.ItemTitle`).

Ces règles permettent de déplacer un jour un module dans sa propre base, ou son propre service, sans toucher aux autres.

## Lectures et écritures

- Lectures : `AsNoTracking()` et projection directe vers la réponse avec `Select(...)`. `NotFoundException` si la ressource n'existe pas.
- Écritures : chargez l'entité, modifiez-la par ses méthodes, puis un seul `SaveChangesAsync` à la fin du handler, ce qui est atomique.
- Un `SaveChangesAsync` ne concerne qu'un module. Une opération qui modifie deux modules n'est pas atomique : utilisez des événements d'intégration avec un outbox quand ce besoin apparaît.

## Création du schéma en développement

En Development, `InitializeModuleDatabasesAsync()` lance l'initialiseur de chaque module ([`ModuleDatabaseInitializer`](../src/Lab.Shared/Persistence/ModuleDatabaseInitializer.cs)). `EnsureCreated` ne convient pas ici : il ne crée rien dès que la base contient une table, donc seul le premier module serait créé. L'initialiseur crée les tables d'un module uniquement si son schéma n'existe pas.

## Migrations

Pour passer aux migrations, créez-les module par module :

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate \
  --project src/Modules/Catalog/Lab.Modules.Catalog \
  --startup-project src/Lab.Api \
  --context CatalogDbContext \
  --output-dir Persistence/Migrations
```

Répétez pour chaque module, puis retirez l'appel à `InitializeModuleDatabasesAsync()` de `Program.cs` et appliquez les migrations au déploiement (`dotnet ef migrations script --idempotent` ou `dotnet ef migrations bundle`, une fois par `DbContext`). Chaque module garde son historique dans `<schéma>.__EFMigrationsHistory`.
