# Tests

**Français** | [English](en/testing.md)

```bash
dotnet test --solution Lab.slnx
```

| Suite | Périmètre | Docker requis |
| --- | --- | --- |
| [`Lab.UnitTests`](../tests/Lab.UnitTests) | Noyau partagé (médiateur, behaviors, enregistrement des modules), entités et validateurs de chaque module | Non |
| [`Lab.ArchitectureTests`](../tests/Lab.ArchitectureTests) | Frontières entre modules, schémas, structure des slices | Non |
| [`Lab.IntegrationTests`](../tests/Lab.IntegrationTests) | Modules de bout en bout (HTTP, appels entre modules, PostgreSQL), contrat d'erreur | Oui, pour les tests basés sur Testcontainers |

Les trois suites utilisent xUnit v3 sur Microsoft.Testing.Platform et Shouldly. Les types des modules étant `internal`, chaque module déclare `InternalsVisibleTo` pour les trois projets de tests.

## Tests unitaires

Rangés comme le code : `Shared/` pour le noyau, `Modules/<Nom>/` pour chaque module.

- **Médiateur** ([`SenderTests`](../tests/Lab.UnitTests/Shared/Messaging/SenderTests.cs)) : un message de test dans le vrai conteneur d'injection, ordre du pipeline.
- **Enregistrement des modules** ([`ModuleServiceCollectionExtensionsTests`](../tests/Lab.UnitTests/Shared/Modules/ModuleServiceCollectionExtensionsTests.cs)) : `AddModuleComponents()` trouve les handlers, validateurs et endpoints internes d'un module, et seulement les siens.
- **Behaviors** : `LoggingBehavior` avec un faux logger, `ValidationBehavior` avec un vrai validateur.
- **Entités et validateurs** : `ItemTests`, `CreateItemValidatorTests`, `OrderTests`, `PlaceOrderValidatorTests`.

Les handlers utilisent EF Core directement ; ils sont couverts par les tests d'intégration.

## Tests d'architecture

Voir [Architecture › Règles vérifiées](architecture.md#règles-vérifiées). Les modules sont découverts à partir des références de l'hôte (`Helpers/Solution.cs`) et les noms sont calculés à partir des assemblies, pour fonctionner après le renommage du template. Le schéma de chaque `DbContext` est lu dans son modèle EF Core, sans connexion à la base.

## Tests d'intégration

- [`ApiFactory`](../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) démarre l'hôte avec tous les modules contre un conteneur `postgres:17-alpine` (Testcontainers) ; les tables de chaque module sont créées au démarrage.
- [`CatalogEndpointsTests`](../tests/Lab.IntegrationTests/Modules/Catalog/CatalogEndpointsTests.cs) : 201, 200, 400, 404, 409, santé.
- [`OrdersEndpointsTests`](../tests/Lab.IntegrationTests/Modules/Orders/OrdersEndpointsTests.cs) : commande d'un article existant (appel à `ICatalogApi`), article inconnu, quantité invalide, commande introuvable, et vérification que chaque module a ses tables dans son schéma.
- [`ErrorResponseTests`](../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) : contrat d'erreur sans base de données.

## Couverture

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```
