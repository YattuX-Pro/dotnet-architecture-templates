# Persistance

[English](../persistence.md) | **Français**

La persistance utilise EF Core 10 avec PostgreSQL (Npgsql). La couche Application ne dépend que de deux sortes de ports déclarés dans le Domain : un **Unit of Work** et des **dépôts**. Les types EF Core ne sortent jamais de la couche Infrastructure.

## Unit of Work

[`IUnitOfWork`](../../src/Lab.Domain/Abstractions/IUnitOfWork.cs) est la seule dépendance de persistance d'un handler :

```csharp
public interface IUnitOfWork
{
    IItemRepository Items { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken);
}
```

Les responsabilités sont réparties ainsi :

| Composant | Responsabilité |
| --- | --- |
| Dépôt (`IItemRepository`) | Lectures, et préparation des modifications (`Add`, …). N'enregistre jamais. |
| Unit of Work (`IUnitOfWork`) | Expose tous les dépôts et enregistre les modifications préparées en une seule transaction. |
| Handler | Décide quand enregistrer : une fois, quand toutes les règles métier sont passées. |

```csharp
var item = Item.Create(request.Title, clock.GetUtcNow());
if (await unitOfWork.Items.ExistsWithTitleAsync(item.Title, cancellationToken))
{
    throw new ConflictException(...);   // rien n'a été écrit
}

unitOfWork.Items.Add(item);
await unitOfWork.SaveChangesAsync(cancellationToken);
```

### Implémentation

[`UnitOfWork`](../../src/Lab.Infrastructure/Persistence/UnitsOfWork/UnitOfWork.cs) encapsule l'`AppDbContext` scoped. Les dépôts sont créés à la demande par le Unit of Work avec le même `DbContext` : tout ce qu'ils préparent est enregistré par un seul `SaveChangesAsync`, qu'EF Core exécute dans une transaction de base de données.

| Enregistrement | Durée de vie |
| --- | --- |
| `AppDbContext` (`AddDbContext`, `UseNpgsql`) | Scoped |
| `IUnitOfWork` → `UnitOfWork` | Scoped |
| Dépôts | Non enregistrés ; créés par `UnitOfWork` |

Les implémentations des dépôts sont `internal`. Les handlers ne peuvent pas les injecter, et `UnitOfWorkConventionTests` échoue si un type de feature prend une interface de dépôt dans son constructeur.

### Transactions explicites

`SaveChangesAsync` est déjà atomique. Utilisez `ExecuteInTransactionAsync` quand un cas d'utilisation doit enregistrer plusieurs fois tout en restant « tout ou rien », par exemple pour obtenir une valeur générée par la base avant d'écrire des lignes qui en dépendent :

```csharp
await unitOfWork.ExecuteInTransactionAsync(async ct =>
{
    unitOfWork.Orders.Add(order);
    await unitOfWork.SaveChangesAsync(ct);      // numéro de commande généré par la base

    unitOfWork.Invoices.Add(Invoice.For(order));
}, cancellationToken);                          // SaveChanges final + commit, ou rollback
```

Comportement :

- Ouvre une transaction, exécute l'opération, appelle `SaveChangesAsync`, puis valide (commit).
- En cas d'exception, la transaction est annulée (rollback), le change tracker est vidé pour que les modifications en échec ne soient pas réenregistrées plus tard, et l'exception est relancée.
- S'exécute dans la stratégie d'exécution d'EF Core : tout le bloc est rejoué si une stratégie de reconnexion est activée (`EnableRetryOnFailure`).
- Si une transaction est déjà ouverte, l'opération s'y joint et c'est l'appelant extérieur qui valide.

## Dépôts

Les ports vivent dans `Domain/<Feature>/Repositories/`, les implémentations dans `Infrastructure/Persistence/Repositories/`.

- Les lectures seules utilisent `AsNoTracking()` (voir `ItemRepository.GetByIdAsync`).
- Les méthodes qui chargent une entité pour la modifier doivent renvoyer une entité suivie (tracked).
- Les dépôts n'exposent jamais de `SaveChanges*` (`UnitOfWorkConventionTests.Les_depots_n_enregistrent_pas_eux_memes`).
- Chaque interface de dépôt doit être exposée comme propriété de `IUnitOfWork` (`Chaque_depot_est_expose_par_le_unit_of_work`).

Pour ajouter un dépôt, voir [Ajouter une feature › Ajouter une feature avec un nouvel agrégat](adding-a-feature.md#ajouter-une-feature-avec-un-nouvel-agrégat).

## Modèle EF Core

- [`AppDbContext`](../../src/Lab.Infrastructure/Persistence/Contexts/AppDbContext.cs) expose un `DbSet<T>` par agrégat et applique chaque `IEntityTypeConfiguration<T>` de l'assembly.
- Le mapping est configuré avec l'API fluente dans `Persistence/Configurations/` ([`ItemConfiguration`](../../src/Lab.Infrastructure/Persistence/Configurations/ItemConfiguration.cs)) ; les entités ne portent aucun attribut.
- Les clés sont générées par le domaine (`Guid.CreateVersion7`) : les configurations déclarent `ValueGeneratedNever()`.
- Réutilisez les constantes du domaine pour les contraintes de colonnes (`HasMaxLength(Item.TitleMaxLength)`).
- Les noms de tables sont explicites et en minuscules (`ToTable("items")`).

## Migrations

En environnement `Development`, [`DatabaseInitializer.EnsureDatabaseCreatedAsync`](../../src/Lab.Infrastructure/Persistence/Initializers/DatabaseInitializer.cs) crée le schéma au démarrage avec `EnsureCreated`. L'exemple tourne ainsi sans configuration, mais ce mode est incompatible avec les migrations. Changez dès que votre modèle est stable :

```bash
dotnet tool install --global dotnet-ef        # une fois par machine

dotnet ef migrations add Initial \
  --project src/Lab.Infrastructure \
  --startup-project src/Lab.Api
```

Puis, dans `Program.cs`, remplacez `EnsureDatabaseCreatedAsync()` par votre stratégie de migration :

| Stratégie | Quand |
| --- | --- |
| `db.Database.MigrateAsync()` au démarrage, en Development uniquement | Confort en local |
| `dotnet ef migrations bundle` exécuté par le pipeline de déploiement | Recommandé pour les environnements partagés |
| `dotnet ef migrations script --idempotent` appliqué par un DBA ou un outil | Changements contrôlés en production |

`Microsoft.EntityFrameworkCore.Design` est référencé par `Lab.Api` pour qu'il puisse servir de projet de démarrage.

## Health check

`AddInfrastructure` enregistre un health check EF Core nommé `database` (`AddDbContextCheck<AppDbContext>`). `GET /health` renvoie `200 Healthy` quand la base est joignable et `503 Unhealthy` sinon.

## Tests

- **Les tests unitaires** utilisent [`FakeUnitOfWork`](../../tests/Lab.UnitTests/Fakes/FakeUnitOfWork.cs), qui expose des dépôts en mémoire et compte les appels à `SaveChangesAsync`, pour vérifier qu'un handler enregistre une fois ou pas du tout.
- **Les tests d'intégration** de [`UnitOfWorkTests`](../../tests/Lab.IntegrationTests/Persistence/UnitOfWorkTests.cs) vérifient contre PostgreSQL que rien n'est écrit avant `SaveChangesAsync`, que toutes les modifications préparées sont validées ensemble, et que `ExecuteInTransactionAsync` valide ou annule le tout.
