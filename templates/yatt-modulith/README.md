# Monolithe modulaire

**Français** | [English](README.en.md)

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)

Application .NET 10 organisée en monolithe modulaire : un seul déploiement, des modules indépendants qui communiquent par des contrats publics et possèdent chacun leur schéma de base de données. Cette solution est générée par le template `yatt-modulith` du package [Yatt.Templates](https://www.nuget.org/packages/Yatt.Templates).

```bash
dotnet new install Yatt.Templates
dotnet new yatt-modulith -o Contoso.Shop
```

Pas sûr que ce soit le bon template ? Le guide [Choisir une architecture](https://github.com/YattuX-Pro/dotnet-architecture-templates/blob/main/docs/choosing-an-architecture.md) compare `yatt-clean`, `yatt-vsa` et `yatt-modulith` : quand choisir chacun, ses compromis, et comment passer de l'un à l'autre.

## Fonctionnalités

- **Modules isolés** : un projet par module, dont tous les types sont `internal` sauf son point d'entrée `<Nom>Module`.
- **Contrats entre modules** : un module n'utilise un autre module que par son projet `Contracts` (interfaces et DTO). L'exemple montre `Orders` qui interroge `Catalog` par `ICatalogApi`.
- **Un schéma par module** : une base PostgreSQL, un `DbContext`, un schéma, des migrations EF Core versionnées et un historique de migrations par module, sans clé étrangère entre schémas. Reprise automatique sur erreur transitoire, unicité garantie par index, listes paginées.
- **Vertical slices dans chaque module** : le dossier `Features/<Cas>/` regroupe endpoint, message, validateur, handler et réponse, un fichier par type, découverts automatiquement.
- **Événements entre modules** : `Orders` publie `OrderPlacedIntegrationEvent`, `Catalog` y réagit. Outbox transactionnel (aucun événement perdu), inbox idempotent (aucun doublon traité), nouvelles tentatives et traçage de bout en bout.
- **Noyau partagé** : médiateur maison (`ISender`) avec journalisation et validation, contrat d'erreur `ProblemDetails` RFC 9457 commun à tous les modules.
- **Sécurité par défaut** : jetons JWT vérifiés (`dotnet user-jwts` en local), autorisation par permission déclarée par chaque module (`catalog:write`, `orders:write`), utilisateur courant via `ICurrentUser`, limitation de débit avec 429 ProblemDetails, CORS fermé sauf origines listées.
- **Indépendant du serveur d'authentification** : toute la sécurité est dans l'hôte (`Lab.Api/Security`) ; les modules ne voient que `ICurrentUser` et leurs noms de permissions. Keycloak, Entra ID, Auth0, Okta ou tout serveur OpenID Connect se branchent par configuration (`Authentication:Claims`), sans changer le code.
- **Observabilité** : traces, métriques et logs OpenTelemetry exportés en OTLP, logs JSON en production, sondes `/health/live` et `/health/ready` séparées.
- **Frontières vérifiées** : les tests d'architecture font échouer le build si un module référence l'implémentation d'un autre, expose un type public, partage un schéma ou lit lui-même les jetons. Un type par fichier, partout.
- **Trois suites de tests** : unitaires, d'architecture et d'intégration (WebApplicationFactory + Testcontainers).
- **Socle d'ingénierie** : Central Package Management, types référence nullables, avertissements traités comme erreurs, Dockerfile, Docker Compose, CI GitHub Actions et Dependabot.

## Démarrage rapide

**Prérequis :** [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) et Docker.

```bash
# API, PostgreSQL et tableau de bord OpenTelemetry dans des conteneurs
docker compose -f deploy/docker-compose.yml up --build
# API : http://localhost:8080   OpenAPI : /openapi/v1.json   Santé : /health/live, /health/ready
# Traces, métriques et logs : http://localhost:18888

# Ou l'API sur la machine, la base dans Docker
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Lab.Api        # http://localhost:5080

# Un jeton pour les écritures
dotnet user-jwts create --project src/Lab.Api --scope catalog:write --scope orders:write

# Compiler et tester
dotnet build Lab.slnx
dotnet test --solution Lab.slnx
```

Voir [Démarrage](docs/getting-started.md) pour les premières étapes après la génération.

## Architecture

```mermaid
flowchart LR
    Host["Lab.Api<br/>hôte"] --> Catalog["Module Catalog<br/>schéma catalog"]
    Host --> Orders["Module Orders<br/>schéma orders"]
    Orders -->|ICatalogApi| Contracts["Catalog.Contracts"]
    Catalog -->|implémente| Contracts
    Orders -->|publie| OrdersContracts["Orders.Contracts<br/>OrderPlacedIntegrationEvent"]
    Catalog -->|s'abonne| OrdersContracts
    Catalog --> Shared["Lab.Shared<br/>médiateur, behaviors, erreurs,<br/>outbox, persistance, sécurité"]
    Orders --> Shared
```

L'hôte compose les modules et gère ce qui est commun au HTTP. Chaque module enregistre sa base, ses handlers, ses validateurs, ses endpoints, ses permissions et ses abonnements aux événements. Un module ne connaît des autres que leurs contrats : interfaces pour les appels synchrones, événements d'intégration pour le reste.

Détails : [docs/architecture.md](docs/architecture.md).

## Structure du projet

```
├── src/
│   ├── Lab.Api/                            Hôte : Program.cs, exceptions, sécurité, limitation de débit, observabilité
│   ├── Lab.Shared/                         Noyau : médiateur, behaviors, endpoints, exceptions, persistance,
│   │                                       outbox et inbox, pagination, contrat de sécurité (ICurrentUser), base des modules
│   └── Modules/
│       ├── Catalog/
│       │   ├── Lab.Modules.Catalog/            Slices, Domain, CatalogDbContext et migrations, contrat, abonnements
│       │   └── Lab.Modules.Catalog.Contracts/  ICatalogApi, CatalogItem
│       └── Orders/
│           ├── Lab.Modules.Orders/             Slices, Domain, OrdersDbContext et migrations
│           └── Lab.Modules.Orders.Contracts/   OrderPlacedIntegrationEvent
├── tests/
│   ├── Lab.UnitTests/                      Noyau, entités et validateurs des modules
│   ├── Lab.ArchitectureTests/              Frontières des modules, schémas, slices, un type par fichier, sécurité
│   └── Lab.IntegrationTests/               Modules de bout en bout contre PostgreSQL (Testcontainers),
│                                           événements, sécurité, santé, migrations
├── deploy/docker-compose.yml               API + PostgreSQL + tableau de bord OpenTelemetry
└── docs/                                   Documentation de référence et ADR
```

`Lab` est le nom générique du template. Dans une solution générée, il devient le nom passé à `-n`/`-o`.

## Ajouter une feature ou un module

- **Un cas d'utilisation** : un dossier `Features/<Cas>/`, un fichier par type, dans le module qui possède les données.
- **Un appel à un autre module** : une méthode dans son projet `Contracts`, implémentée dans son dossier `PublicApi/`.
- **Prévenir les autres modules** : un événement `<Fait>IntegrationEvent` dans le projet `Contracts`, publié avec `db.AddIntegrationEvent(...)`, traité par un handler dans `IntegrationEvents/` du module abonné.
- **Un module** : un projet `Lab.Modules.<Nom>`, une classe `<Nom>Module`, un `DbContext` dans son schéma, et une ligne dans `Program.cs`.

Guide complet : [docs/adding-a-feature.md](docs/adding-a-feature.md).

## Documentation

| Sujet | Description |
| --- | --- |
| [Démarrage](docs/getting-started.md) | Installer, générer, lancer, premières étapes |
| [Architecture](docs/architecture.md) | Hôte, noyau, modules, contrats, schémas, règles vérifiées |
| [Ajouter une feature](docs/adding-a-feature.md) | Nouvelle slice, appel à un autre module, nouveau module |
| [Persistance](docs/persistence.md) | Un `DbContext` et un schéma par module, pagination, migrations par module |
| [Événements entre modules](docs/integration-events.md) | Outbox, inbox, cohérence à terme, nouvelles tentatives |
| [Sécurité](docs/security.md) | Jetons JWT, permissions par module, changer de serveur d'authentification, limitation de débit, CORS |
| [Observabilité](docs/observability.md) | OpenTelemetry, logs structurés, sondes de santé |
| [Gestion des erreurs](docs/error-handling.md) | Types d'exceptions, contrat ProblemDetails |
| [Tests](docs/testing.md) | Suites de tests, Testcontainers, couverture |
| [Configuration](docs/configuration.md) | Paramètres, environnements, Docker, build et packages |
| [Conventions](docs/conventions.md) | Organisation du code, nommage, branches et commits |
| [Architecture decision records](docs/adr/README.md) | Pourquoi les grands choix de conception ont été faits (en anglais) |

## Stack technique

| Domaine | Choix |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core Minimal APIs |
| Persistance | EF Core 10, Npgsql, PostgreSQL 17 (un schéma par module) |
| Validation | FluentValidation 12 |
| Sécurité | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`), rate limiting ASP.NET Core |
| Observabilité | OpenTelemetry (OTLP), tableau de bord Aspire en local |
| Description de l'API | `Microsoft.AspNetCore.OpenApi` |
| Tests | xUnit v3 sur Microsoft.Testing.Platform, Shouldly, NetArchTest, Testcontainers |
| Livraison | Image Docker multi-étapes, Docker Compose, GitHub Actions, Dependabot |

## Intégration continue

Le workflow [CI](.github/workflows/ci.yml) tourne sur les push vers `main` et `develop` et sur les pull requests : restore, build en Release, tous les tests avec couverture Cobertura, puis build de l'image Docker. [Dependabot](.github/dependabot.yml) propose les mises à jour des packages NuGet et des actions GitHub.
