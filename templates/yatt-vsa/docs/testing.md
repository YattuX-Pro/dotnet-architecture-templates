# Tests

**Français** | [English](en/testing.md)

```bash
dotnet test --solution Lab.slnx
```

| Suite | Périmètre | Docker requis |
| --- | --- | --- |
| [`Lab.UnitTests`](../tests/Lab.UnitTests) | Entités, validateurs, behaviors, médiateur, découverte des endpoints | Non |
| [`Lab.ArchitectureTests`](../tests/Lab.ArchitectureTests) | Isolation des slices, structure d'une slice, dossiers de `Common/` | Non |
| [`Lab.IntegrationTests`](../tests/Lab.IntegrationTests) | Slices de bout en bout (HTTP, handler, PostgreSQL), contrat d'erreur | Oui, pour les tests basés sur Testcontainers |

Les trois suites utilisent xUnit v3 sur Microsoft.Testing.Platform et Shouldly pour les assertions.

## Tests unitaires

Ils ne touchent ni HTTP ni la base :

- **Entités** ([`ItemTests`](../tests/Lab.UnitTests/Domain/Items/ItemTests.cs)) : création, règles métier, `DomainException`.
- **Validateurs** ([`CreateItemValidatorTests`](../tests/Lab.UnitTests/Features/Items/CreateItem/CreateItemValidatorTests.cs)) avec `FluentValidation.TestHelper`.
- **Behaviors** : `LoggingBehavior` avec un faux logger, `ValidationBehavior` avec les vrais validateurs.
- **Médiateur** ([`SenderTests`](../tests/Lab.UnitTests/Common/Messaging/SenderTests.cs)) : un message de test et son handler, dans le vrai conteneur d'injection ; ordre du pipeline ; enregistrement des handlers et validateurs des slices.

Les handlers ne sont pas testés unitairement : ils utilisent EF Core directement, et un faux `DbContext` testerait le faux plutôt que les requêtes. Ils sont couverts par les tests d'intégration contre un vrai PostgreSQL.

## Tests d'architecture

Écrits avec NetArchTest et la réflexion, ils vérifient les règles décrites dans [Architecture › Règles vérifiées](architecture.md#règles-vérifiées). Les namespaces sont calculés à partir des types, jamais écrits en dur, pour fonctionner après le renommage du template.

## Tests d'intégration

- [`ApiFactory`](../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) démarre l'API en mémoire avec `WebApplicationFactory` contre un conteneur `postgres:17-alpine` lancé par Testcontainers. Le schéma est créé au démarrage (environnement Development).
- [`ItemEndpointsTests`](../tests/Lab.IntegrationTests/Features/Items/ItemEndpointsTests.cs) couvre chaque slice : 201, 200, 400, 404, 409, santé.
- [`ErrorResponseTests`](../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) vérifie le contrat d'erreur sans base de données, avec un `ISender` qui lève l'exception choisie (voir [Gestion des erreurs › Tests](error-handling.md#tests)).

## Couverture

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```

La CI publie les rapports Cobertura en artefact.
