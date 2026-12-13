# Conventions

**Français** | [English](en/conventions.md)

## Organisation du code

- Un projet par module (`Lab.Modules.<Nom>`) et, si un autre module en a besoin, un projet de contrats (`Lab.Modules.<Nom>.Contracts`).
- Dans un module, tout est `internal` sauf la classe `<Nom>Module`, qui expose `Add<Nom>Module()` et la constante `Schema`.
- Dans un module : `Features/<Cas>/` pour chaque slice, avec un fichier par type (commande ou requête, DTO, validateur, handler, endpoint), `Domain/` pour les entités, `Persistence/` pour le `DbContext` et ses configurations, `PublicApi/` pour l'implémentation des contrats.
- Un type par fichier, partout, et le fichier porte le nom du type. Pas d'exception, slices comprises.
- Namespaces de portée fichier (file-scoped) ; le namespace correspond au chemin du dossier.
- `Lab.Shared` ne contient que du code technique utile à plusieurs modules ; aucune règle métier.

Ces règles sont vérifiées par les tests d'architecture décrits dans [Architecture › Règles vérifiées](architecture.md#règles-vérifiées).

## Nommage

| Type | Modèle | Exemple |
| --- | --- | --- |
| Projet de module | `Lab.Modules.<Nom>` | `Lab.Modules.Orders` |
| Projet de contrats | `Lab.Modules.<Nom>.Contracts` | `Lab.Modules.Catalog.Contracts` |
| Point d'entrée | `<Nom>Module`, `Add<Nom>Module()` | `CatalogModule` |
| Contrat | `I<Nom>Api` | `ICatalogApi` |
| Schéma | nom du module en minuscules | `catalog` |
| Routes | préfixées par le module | `/catalog/items`, `/orders` |
| Slice (dossier et fichier) | `<Verbe><Nom>` | `PlaceOrder` |
| Message, réponse | `<Cas>Command`, `<Cas>Query`, `<Cas>Response` | `PlaceOrderCommand` |
| Validateur, handler, endpoint | `<Cas>Validator`, `<Cas>Handler`, `<Cas>Endpoint` | `PlaceOrderHandler` |
| `DbContext` | `<Nom>DbContext` | `OrdersDbContext` |

## Style C#

- `sealed` par défaut pour les classes et records ; `internal` pour tout type d'un module autre que son point d'entrée.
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
