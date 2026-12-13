# Tests

**Français** | [English](en/testing.md)

La solution contient trois projets de tests. Tous utilisent xUnit v3 sur Microsoft.Testing.Platform (configuré dans [`global.json`](../global.json)) et Shouldly pour les assertions.

```bash
dotnet test --solution Lab.slnx                      # toutes les suites
dotnet test --project tests/Lab.UnitTests            # une seule suite
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura
```

| Projet | Périmètre | Dépendances | Docker |
| --- | --- | --- | --- |
| `Lab.UnitTests` | Règles du domaine, handlers, validateurs, behaviors, sender, conventions de mapping | Faux uniquement | Non |
| `Lab.ArchitectureTests` | Dépendances entre couches, conventions de dossiers et de noms, règles du médiateur et du Unit of Work | Assemblies compilées (NetArchTest, réflexion) | Non |
| `Lab.IntegrationTests` | Pipeline HTTP complet, contrat d'erreur, Unit of Work EF Core | `WebApplicationFactory`, PostgreSQL via Testcontainers | Oui, sauf `ErrorResponseTests` |

Les classes de tests reprennent l'arborescence du code de production (`Application/Features/Items/Commands/CreateItem/CreateItemCommandHandlerTests.cs`).

## Tests unitaires

Les handlers sont construits directement avec les faux de [`tests/Lab.UnitTests/Fakes`](../tests/Lab.UnitTests/Fakes). Ni conteneur, ni sender, ni base de données.

| Faux | Rôle |
| --- | --- |
| `FakeUnitOfWork` | Dépôts en mémoire ; `SaveCount` compte les enregistrements du handler |
| `InMemoryItemRepository` | `IItemRepository` basé sur une liste ; `All` expose les éléments stockés |
| `FixedClock` | `TimeProvider` qui renvoie un instant fixe |
| `FakeLogger`, `SharedFakeLogger`, `LogEntry` | Capturent les entrées de log et leurs niveaux pour les tests de behaviors |
| `RecordingBehavior` | Enregistre l'ordre d'exécution du pipeline dans `SenderTests` |

```csharp
[Fact]
public async Task HandleAsync_enregistre_l_element_et_le_renvoie()
{
    var now = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    var unitOfWork = new FakeUnitOfWork();
    var handler = new CreateItemCommandHandler(unitOfWork, new FixedClock(now));

    var response = await handler.HandleAsync(new CreateItemCommand("Lab 01"), TestContext.Current.CancellationToken);

    var item = unitOfWork.Items.All.ShouldHaveSingleItem();
    response.ShouldBe(new CreateItemResponse(item.Id, "Lab 01", now));
}
```

Pour chaque handler, couvrez le cas qui réussit, chaque exception attendue et le nombre d'enregistrements (un en cas de succès, zéro en cas d'échec).

[`MappingConventionTests`](../tests/Lab.UnitTests/Application/Mappings/MappingConventionTests.cs) trouve chaque `…Response` de `Features/<Feature>` et compile un mapping Mapster depuis les entités de `Domain/<Feature>/Entities` avec `RequireDestinationMemberSource = true`. Une propriété de réponse sans équivalent dans l'entité fait échouer le test.

## Tests d'architecture

| Classe de tests | Règles |
| --- | --- |
| [`LayerDependencyTests`](../tests/Lab.ArchitectureTests/Layers/LayerDependencyTests.cs) | Le Domain ne dépend de rien (ni EF Core, ni ASP.NET Core, ni Mapster, ni FluentValidation) ; l'Application ne dépend ni de l'Infrastructure, ni de l'Api, ni d'EF Core, ni d'ASP.NET Core ; l'Infrastructure ne dépend pas de l'Api |
| [`FolderConventionTests`](../tests/Lab.ArchitectureTests/Conventions/FolderConventionTests.cs) | Suffixe de rôle ↔ dossier, emplacement des interfaces, organisation en vertical slices, handler et validateur à côté de leur message, behaviors dans `Behaviors/` |
| [`MessagingConventionTests`](../tests/Lab.ArchitectureTests/Conventions/MessagingConventionTests.cs) | Chaque message a exactement un handler ; les endpoints n'injectent pas de handler |
| [`UnitOfWorkConventionTests`](../tests/Lab.ArchitectureTests/Conventions/UnitOfWorkConventionTests.cs) | Les dépôts n'exposent pas de `SaveChanges*` ; chaque dépôt est une propriété de `IUnitOfWork` ; les types des features n'injectent pas de dépôt |

Les messages d'échec listent les types fautifs et indiquent la correction. Quand vous ajoutez un nouveau rôle ou une nouvelle règle d'architecture, ajoutez-la ici pour qu'elle reste vérifiée.

## Tests d'intégration

### Contre PostgreSQL

[`ApiFactory`](../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) démarre un conteneur `postgres:17-alpine` avec Testcontainers, y fait pointer `ConnectionStrings:Database` et héberge l'API en mémoire avec `WebApplicationFactory<Program>`. Il est partagé par classe de tests via `IClassFixture<ApiFactory>`  ; les migrations des deux contextes s'appliquent au démarrage car la factory tourne en `Development`. Elle fournit aussi une clé `Jwt:SigningKey` de test, et `CreateAuthenticatedClientAsync()` renvoie un client connecté : il crée un compte et obtient son jeton par les vrais endpoints `/auth/register` et `/auth/login`.

- [`ItemEndpointsTests`](../tests/Lab.IntegrationTests/Endpoints/ItemEndpointsTests.cs) : aller-retour 201/200, 400, 404, 409, `/health`.
- [`UnitOfWorkTests`](../tests/Lab.IntegrationTests/Persistence/UnitOfWorkTests.cs) : instances scoped, aucune écriture avant l'enregistrement, validation unique, commit et rollback des transactions. Chaque test écrit dans un scope d'injection et relit dans un autre.

Prérequis : un démon Docker accessible par l'utilisateur courant. En CI, les runners `ubuntu-latest` le fournissent. Utilisez des valeurs uniques (titres, identifiants) par test, car le conteneur est partagé au sein d'une classe.

### Sans base de données

[`ErrorApiFactory`](../tests/Lab.IntegrationTests/Fixtures/ErrorApiFactory.cs) lance l'API en `Production` avec une chaîne de connexion factice et permet à chaque test de remplacer `ISender` par [`ThrowingSender`](../tests/Lab.IntegrationTests/Fakes/ThrowingSender.cs). [`ErrorResponseTests`](../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) s'en sert pour vérifier le contrat ProblemDetails de chaque type d'exception, y compris qu'une 500 ne laisse fuiter ni message, ni nom de type, ni pile d'appel.

## Nommage

Les méthodes de test décrivent un comportement sous la forme `Sujet_comportement_attendu` (par exemple `HandleAsync_leve_NotFoundException_si_l_element_n_existe_pas`). Passez `TestContext.Current.CancellationToken` aux appels asynchrones pour que l'annulation des tests se propage.

## Couverture

La CI lance les suites avec `Microsoft.Testing.Extensions.CodeCoverage` et publie les rapports Cobertura dans l'artefact `coverage`. En local :

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```
