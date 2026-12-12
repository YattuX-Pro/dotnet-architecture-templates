# Conventions

**Français** | [English](en/conventions.md)

## Organisation du code

- Une slice par dossier : `Features/<Feature>/<Cas>/<Cas>.cs`, qui regroupe le message, la réponse, le validateur, le handler et l'endpoint du cas d'utilisation. C'est la seule exception à la règle « un type par fichier ».
- Partout ailleurs (`Domain/`, `Common/`), un type par fichier, et le fichier porte le nom du type.
- Namespaces de portée fichier (file-scoped) ; le namespace correspond au chemin du dossier.
- Sous `Common/`, un dossier par rôle technique (`Messaging`, `Behaviors`, `Endpoints`, `Exceptions`, `ExceptionHandlers`, `Persistence`).
- Chaque zone technique expose une méthode d'extension `Add<Zone>()` (`AddMessaging`, `AddPersistence`, `AddEndpoints`) appelée par `Program.cs`.

Ces règles sont vérifiées par les tests d'architecture décrits dans [Architecture › Règles vérifiées](architecture.md#règles-vérifiées).

## Nommage

| Type | Modèle | Exemple |
| --- | --- | --- |
| Slice (dossier et fichier) | `<Verbe><Nom>` | `CreateItem` |
| Commande | `<Cas>Command` | `CreateItemCommand` |
| Requête | `<Cas>Query` | `GetItemQuery` |
| Réponse | `<Cas>Response` | `CreateItemResponse` |
| Validateur | `<Cas>Validator` | `CreateItemValidator` |
| Handler | `<Cas>Handler` | `CreateItemHandler` |
| Endpoint | `<Cas>Endpoint` | `CreateItemEndpoint` |
| Configuration EF | `<Entité>Configuration` | `ItemConfiguration` |
| Gestionnaire d'exception | `<Exception>Handler` | `NotFoundExceptionHandler` |

## Style C#

- `sealed` par défaut pour les classes et records.
- Constructeurs primaires pour l'injection de dépendances.
- Records pour les messages et les réponses.
- Les méthodes asynchrones se terminent par `Async` et prennent un `CancellationToken` en dernier paramètre, propagé à chaque appel.
- Protégez les points d'entrée publics avec `ArgumentNullException.ThrowIfNull`.
- Utilisez `TimeProvider` plutôt que `DateTime.UtcNow` / `DateTimeOffset.UtcNow`.
- Préférez les générateurs `LoggerMessage` ou les templates structurés ; n'interpolez jamais de valeurs dans les messages de log.

Les règles de formatage sont définies dans [`.editorconfig`](../.editorconfig). Lancez `dotnet format` avant de committer.

## Branches

| Branche | Rôle |
| --- | --- |
| `main` | Versions publiées ; les tags `vX.Y.Z` sont créés ici |
| `develop` | Branche d'intégration ; chaque changement y arrive par pull request |
| `feat/*`, `fix/*`, `docs/*`, `refactor/*`, `chore/*` | Branches de travail courtes, créées depuis `develop` |

## Commits

Les commits suivent [Conventional Commits](https://www.conventionalcommits.org/fr/) : `type(portée): résumé`, où `type` vaut `feat`, `fix`, `docs`, `refactor`, `test`, `build`, `ci` ou `chore`. Les pull requests sont mergées en squash.

## Versions

Les versions publiées suivent le [Semantic Versioning](https://semver.org/lang/fr/) et sont taguées `vX.Y.Z` sur `main`.
