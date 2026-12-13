# Tests

**Français** | [English](en/testing.md)

```bash
dotnet test --solution Lab.slnx
```

| Suite | Périmètre | Docker requis |
| --- | --- | --- |
| [`Lab.UnitTests`](../tests/Lab.UnitTests) | Entités, validateurs, behaviors, médiateur, découverte des endpoints, permissions et mapping des claims, pagination | Non |
| [`Lab.ArchitectureTests`](../tests/Lab.ArchitectureTests) | Isolation des slices, structure d'une slice, un type par fichier, sécurité confinée à `Common/Security`, dossiers de `Common/`, emplacement des migrations | Non |
| [`Lab.IntegrationTests`](../tests/Lab.IntegrationTests) | Slices de bout en bout (HTTP, handler, PostgreSQL), contrat d'erreur, sécurité, santé, migrations | Oui, pour les tests basés sur Testcontainers |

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

- [`ApiFactory`](../tests/Lab.IntegrationTests/Fixtures/ApiFactory.cs) démarre l'API en mémoire avec `WebApplicationFactory` contre un conteneur `postgres:17-alpine` lancé par Testcontainers. Les migrations s'appliquent au démarrage (environnement Development). `CreateWriterClient()` renvoie un client qui envoie un jeton avec le scope `items:write`.
- [`TestJwt`](../tests/Lab.IntegrationTests/Fixtures/TestJwt.cs) émet de **vrais jetons signés** avec une clé propre aux tests, et configure l'API pour les accepter. La validation (signature, émetteur, audience, expiration) est celle de la production : rien n'est contourné.
- [`ItemEndpointsTests`](../tests/Lab.IntegrationTests/Features/Items/ItemEndpointsTests.cs) et [`ListItemsEndpointTests`](../tests/Lab.IntegrationTests/Features/Items/ListItemsEndpointTests.cs) couvrent chaque slice : 201, 200, 400, 404, 409, pagination.
- [`ErrorResponseTests`](../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) vérifie le contrat d'erreur sans base de données, avec un `ISender` qui lève l'exception choisie (voir [Gestion des erreurs › Tests](error-handling.md#tests)).
- `Security/` : [`AuthorizationTests`](../tests/Lab.IntegrationTests/Security/AuthorizationTests.cs) (401, 403, 201), [`ClaimsMappingTests`](../tests/Lab.IntegrationTests/Security/ClaimsMappingTests.cs) (jetons façon Keycloak et Auth0, claim forgée ignorée), [`EndpointSecurityConventionTests`](../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) (aucun endpoint d'écriture sans autorisation), [`RateLimitingTests`](../tests/Lab.IntegrationTests/Security/RateLimitingTests.cs) (429 et `Retry-After`), [`CorsTests`](../tests/Lab.IntegrationTests/Security/CorsTests.cs).
- [`HealthEndpointsTests`](../tests/Lab.IntegrationTests/Health/HealthEndpointsTests.cs) : `/health/live` et `/health/ready`, avec et sans base joignable.
- `Persistence/` : [`MigrationTests`](../tests/Lab.IntegrationTests/Persistence/MigrationTests.cs) (toutes les migrations appliquées, aucun changement de modèle sans migration) et [`UniqueTitleTests`](../tests/Lab.IntegrationTests/Persistence/UniqueTitleTests.cs) (l'index unique refuse un doublon).

## Couverture

```bash
dotnet test --solution Lab.slnx --coverage --coverage-output-format cobertura --results-directory TestResults
```

La CI publie les rapports Cobertura en artefact.
