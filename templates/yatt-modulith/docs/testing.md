# Tests

**Français** | [English](en/testing.md)

```bash
dotnet test --solution Lab.slnx
```

| Suite | Périmètre | Docker requis |
| --- | --- | --- |
| [`Lab.UnitTests`](../tests/Lab.UnitTests) | Noyau partagé (médiateur, behaviors, enregistrement des modules, permissions et mapping des claims, pagination, outbox), entités et validateurs de chaque module | Non |
| [`Lab.ArchitectureTests`](../tests/Lab.ArchitectureTests) | Frontières entre modules, schémas, structure des slices, un type par fichier, sécurité confinée à son dossier, outbox et inbox, migrations, événements | Non |
| [`Lab.IntegrationTests`](../tests/Lab.IntegrationTests) | Modules de bout en bout (HTTP, appels entre modules, PostgreSQL), événements, contrat d'erreur, sécurité, santé, migrations | Oui, pour les tests basés sur Testcontainers |

Les trois suites utilisent xUnit v3 sur Microsoft.Testing.Platform et Shouldly. Les types des modules étant `internal`, chaque module déclare `InternalsVisibleTo` pour les trois projets de tests.

## Tests unitaires

Rangés comme le code : `Shared/` pour le noyau, `Modules/<Nom>/` pour chaque module.

- **Médiateur** ([`SenderTests`](../tests/Lab.UnitTests/Shared/Messaging/SenderTests.cs)) : un message de test dans le vrai conteneur d'injection, ordre du pipeline.
- **Enregistrement des modules** ([`ModuleServiceCollectionExtensionsTests`](../tests/Lab.UnitTests/Shared/Modules/ModuleServiceCollectionExtensionsTests.cs)) : `AddModuleComponents()` trouve les handlers, validateurs et endpoints internes d'un module, et seulement les siens.
- **Behaviors** : `LoggingBehavior` avec un faux logger, `ValidationBehavior` avec un vrai validateur.
- **Événements** : [`OutboxMessageTests`](../tests/Lab.UnitTests/Shared/Events/OutboxMessageTests.cs) (états d'un message, troncature de l'erreur), [`IntegrationEventTypeRegistryTests`](../tests/Lab.UnitTests/Shared/Events/IntegrationEventTypeRegistryTests.cs) (résolution d'un type à partir de son nom).
- **Sécurité et pagination** : [`PermissionPoliciesTests`](../tests/Lab.UnitTests/Shared/Security/PermissionPoliciesTests.cs), [`ClaimsMappingTransformationTests`](../tests/Lab.UnitTests/Api/Security/ClaimsMappingTransformationTests.cs), [`PagedResponseTests`](../tests/Lab.UnitTests/Shared/Pagination/PagedResponseTests.cs).
- **Entités et validateurs** : `ItemTests` (dont `RecordOrder`), `CreateItemValidatorTests`, `ListItemsValidatorTests`, `OrderTests`, `PlaceOrderValidatorTests`.

Les handlers utilisent EF Core directement ; ils sont couverts par les tests d'intégration.

## Tests d'architecture

Voir [Architecture › Règles vérifiées](architecture.md#règles-vérifiées). Les modules sont découverts à partir des références de l'hôte (`Helpers/Solution.cs`) et les noms sont calculés à partir des assemblies, pour fonctionner après le renommage du template. Le schéma de chaque `DbContext` est lu dans son modèle EF Core, sans connexion à la base.

## Tests d'intégration

- [`ApiFactory`](../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) démarre l'hôte avec tous les modules contre un conteneur `postgres:17-alpine` (Testcontainers) ; les migrations de chaque module s'appliquent au démarrage et l'outbox est lu toutes les 100 ms. `CreateWriterClient()` renvoie un client qui envoie un jeton avec les scopes `catalog:write` et `orders:write`.
- [`TestJwt`](../tests/Lab.IntegrationTests/Fixtures/TestJwt.cs) émet de **vrais jetons signés** avec une clé propre aux tests, et configure l'API pour les accepter. La validation (signature, émetteur, audience, expiration) est celle de la production : rien n'est contourné.
- [`Eventually`](../tests/Lab.IntegrationTests/Fixtures/Eventually.cs) répète une lecture jusqu'à ce qu'une condition soit vraie ou qu'un délai expire : c'est ainsi qu'on teste un effet asynchrone sans `Task.Delay` fixe.
- [`CatalogEndpointsTests`](../tests/Lab.IntegrationTests/Modules/Catalog/CatalogEndpointsTests.cs) : 201, 200, 400, 404, 409 ; [`ListItemsEndpointTests`](../tests/Lab.IntegrationTests/Modules/Catalog/ListItemsEndpointTests.cs) : pagination, accès public, taille de page bornée.
- [`OrdersEndpointsTests`](../tests/Lab.IntegrationTests/Modules/Orders/OrdersEndpointsTests.cs) : commande d'un article existant (appel à `ICatalogApi`), article inconnu, quantité invalide, commande introuvable, et vérification que chaque module a ses tables (dont outbox, inbox et historique des migrations) dans son schéma.
- `Events/` : [`OrderPlacedEventTests`](../tests/Lab.IntegrationTests/Events/OrderPlacedEventTests.cs) (une commande augmente la quantité commandée de l'article, le message est marqué livré, une double livraison n'a qu'un effet) et [`OutboxRetryTests`](../tests/Lab.IntegrationTests/Events/OutboxRetryTests.cs) (un abonné en échec : nouvelles tentatives jusqu'à `MaxAttempts`, erreur conservée).
- `Security/` : [`AuthorizationTests`](../tests/Lab.IntegrationTests/Security/AuthorizationTests.cs) (401, 403 avec la permission d'un autre module, 201), [`EndpointSecurityConventionTests`](../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) (aucun endpoint d'écriture sans autorisation), [`RateLimitingTests`](../tests/Lab.IntegrationTests/Security/RateLimitingTests.cs) (429 et `Retry-After`), [`CorsTests`](../tests/Lab.IntegrationTests/Security/CorsTests.cs).
- [`HealthEndpointsTests`](../tests/Lab.IntegrationTests/Health/HealthEndpointsTests.cs) : `/health/live` et `/health/ready`, avec et sans base joignable.
- `Persistence/` : [`MigrationTests`](../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs) (pour chaque `DbContext` : migrations appliquées, aucun changement de modèle sans migration) et [`UniqueTitleTests`](../tests/Lab.IntegrationTests/Persistence/UniqueTitleTests.cs) (l'index unique refuse un doublon).
- [`ErrorResponseTests`](../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) : contrat d'erreur sans base de données.

## Couverture

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```
