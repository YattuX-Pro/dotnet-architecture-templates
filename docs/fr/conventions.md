# Conventions

[English](../conventions.md) | **Français**

## Organisation du code

- Un type par fichier ; le fichier porte le nom du type.
- Namespaces de portée fichier (file-scoped) ; le namespace correspond au chemin du dossier.
- Un dossier ne contient que des types d'un même rôle, et porte le nom de ce rôle (`Entities`, `Repositories`, `Behaviors`, `ExceptionHandlers`, …).
- Les cas d'utilisation de l'Application sont des vertical slices : `Features/<Feature>/Commands/<Cas>/` et `Features/<Feature>/Queries/<Cas>/`.
- Chaque couche expose une classe `DependencyInjection` avec une méthode d'extension `Add<Couche>()` ; c'est le seul fichier à la racine du projet.

Ces règles sont vérifiées par les tests d'architecture décrits dans [Architecture › Conventions vérifiées](architecture.md#conventions-vérifiées).

## Nommage

| Type | Modèle | Exemple |
| --- | --- | --- |
| Commande | `<Verbe><Nom>Command` | `CreateItemCommand` |
| Requête | `Get<Nom>Query`, `List<Noms>Query` | `GetItemQuery` |
| Handler | `<Message>Handler` | `CreateItemCommandHandler` |
| Validateur | `<Message>Validator` | `CreateItemCommandValidator` |
| Réponse | `<Cas>Response` | `CreateItemResponse` |
| Dépôt | `I<Entité>Repository` / `<Entité>Repository` | `IItemRepository` |
| Configuration EF | `<Entité>Configuration` | `ItemConfiguration` |
| Endpoints | `<Entité>Endpoints`, `Map<Entité>Endpoints()` | `ItemEndpoints` |
| Gestionnaire d'exception | `<Exception>Handler` | `NotFoundExceptionHandler` |

## Style C#

- `sealed` par défaut pour les classes et records ; `internal` pour les types d'implémentation dont les autres couches n'ont pas besoin (dépôts, Unit of Work, endpoints, gestionnaires d'exceptions).
- Constructeurs primaires pour l'injection de dépendances.
- Records pour les messages et les réponses.
- Les méthodes asynchrones se terminent par `Async` et prennent un `CancellationToken` en dernier paramètre, propagé à chaque appel.
- Protégez les points d'entrée publics avec `ArgumentNullException.ThrowIfNull`.
- Utilisez `TimeProvider` plutôt que `DateTime.UtcNow` / `DateTimeOffset.UtcNow`.
- Préférez les générateurs `LoggerMessage` ou les templates structurés ; n'interpolez jamais de valeurs dans les messages de log.

Les règles de formatage sont définies dans [`.editorconfig`](../../.editorconfig). Lancez `dotnet format` avant de committer.

## Branches

| Branche | Rôle |
| --- | --- |
| `main` | Versions publiées ; les tags `vX.Y.Z` sont créés ici |
| `develop` | Branche d'intégration ; chaque changement y arrive par pull request |
| `feat/*`, `fix/*`, `docs/*`, `refactor/*`, `chore/*` | Branches de travail courtes, créées depuis `develop` |

## Commits

Les commits suivent [Conventional Commits](https://www.conventionalcommits.org/fr/) : `type(portée): résumé`, où `type` vaut `feat`, `fix`, `docs`, `refactor`, `test`, `build`, `ci` ou `chore`. Les pull requests sont mergées en squash : l'historique de `develop` contient un commit conventionnel par changement.

## Versions

Le package du template suit le [Semantic Versioning](https://semver.org/lang/fr/). Voir [Packaging du template › Publier une version](template-packaging.md#publier-une-version).
