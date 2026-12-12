# API Vertical Slice Architecture

**Français** | [English](README.en.md)

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)

API HTTP en .NET 10 organisée en Vertical Slice Architecture : chaque cas d'utilisation vit dans un seul fichier, de la route HTTP à la base de données, et ne dépend d'aucun autre. Cette solution est générée par le template `yatt-vsa` du package [Yatt.Templates](https://www.nuget.org/packages/Yatt.Templates).

```bash
dotnet new install Yatt.Templates
dotnet new yatt-vsa -o Contoso.Orders
```

## Fonctionnalités

- **Une slice par cas d'utilisation** : `Features/<Feature>/<Cas>/<Cas>.cs` contient l'endpoint, le message, le validateur, le handler et la réponse. Ajouter une slice ne modifie aucun autre fichier.
- **Accès direct aux données** : les handlers utilisent `AppDbContext` (EF Core, PostgreSQL), avec projections et `AsNoTracking` pour les lectures. Ni dépôt ni Unit of Work.
- **Médiateur maison** (`ISender`) avec un pipeline de behaviors : journalisation structurée et FluentValidation. Aucune dépendance à MediatR.
- **Domaine protégé** : les règles métier restent dans les entités de `Domain/`, sans EF Core ni ASP.NET Core.
- **Contrat d'erreur uniforme** : exceptions typées traduites en `ProblemDetails` RFC 9457 (400, 404, 409, 500), avec `instance` et `traceId`.
- **Règles d'architecture vérifiées** : une slice ne dépend d'aucune autre, structure et nommage des slices, dossiers de `Common/`.
- **Trois suites de tests** : unitaires, d'architecture (NetArchTest) et d'intégration (WebApplicationFactory + Testcontainers).
- **Socle d'ingénierie** : Central Package Management, types référence nullables, avertissements traités comme erreurs, Dockerfile, Docker Compose, CI GitHub Actions et Dependabot.

## Démarrage rapide

**Prérequis :** [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) et Docker.

```bash
# API et PostgreSQL dans des conteneurs
docker compose -f deploy/docker-compose.yml up --build
# API : http://localhost:8080   OpenAPI : /openapi/v1.json   Santé : /health

# Ou l'API sur la machine, la base dans Docker
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Lab.Api        # http://localhost:5080

# Compiler et tester
dotnet build Lab.slnx
dotnet test --solution Lab.slnx
```

Voir [Démarrage](docs/getting-started.md) pour les premières étapes après la génération.

## Architecture

```mermaid
flowchart LR
    subgraph Features["Features (une slice par cas d'utilisation)"]
        direction TB
        C["CreateItem<br/>endpoint, commande, validateur, handler"]
        G["GetItem<br/>endpoint, requête, handler"]
    end
    Features --> Domain["Domain<br/>entités et règles métier"]
    Features --> Common["Common<br/>ISender, behaviors, endpoints,<br/>erreurs, AppDbContext"]
    Common --> Domain
```

Une requête arrive sur l'endpoint de la slice, qui envoie le message à `ISender`. Le message traverse le pipeline (`LoggingBehavior` → `ValidationBehavior`) puis son handler, qui travaille avec les entités et `AppDbContext`. Les slices ne se connaissent pas entre elles.

Détails : [docs/architecture.md](docs/architecture.md).

## Structure du projet

```
├── src/Lab.Api/
│   ├── Features/<Feature>/<Cas>/   Une slice : endpoint, message, validateur, handler, réponse
│   ├── Domain/                     Entités et règles métier
│   ├── Common/                     Médiateur, behaviors, endpoints, exceptions, persistance
│   └── Program.cs                  Composition root
├── tests/
│   ├── Lab.UnitTests/              Entités, validateurs, behaviors, médiateur
│   ├── Lab.ArchitectureTests/      Isolation et structure des slices
│   └── Lab.IntegrationTests/       Slices de bout en bout contre PostgreSQL (Testcontainers)
├── deploy/docker-compose.yml       API + PostgreSQL pour l'exécution locale
└── docs/                           Documentation de référence et ADR
```

`Lab` est le nom générique du template. Dans une solution générée, il devient le nom passé à `-n`/`-o`.

## Ajouter une feature

Créez `src/Lab.Api/Features/Items/RenameItem/RenameItem.cs` avec `RenameItemCommand`, `RenameItemValidator`, `RenameItemHandler`, `RenameItemResponse` et `RenameItemEndpoint`. C'est tout : l'endpoint, le handler et le validateur sont découverts au démarrage. Guide complet : [docs/adding-a-feature.md](docs/adding-a-feature.md).

## Documentation

| Sujet | Description |
| --- | --- |
| [Démarrage](docs/getting-started.md) | Installer, générer, lancer, premières étapes |
| [Architecture](docs/architecture.md) | Anatomie d'une slice, partage de code, pipeline, règles vérifiées |
| [Ajouter une feature](docs/adding-a-feature.md) | Nouvelle slice, nouvelle feature avec son entité |
| [Persistance](docs/persistence.md) | `AppDbContext` dans les handlers, transactions, migrations |
| [Gestion des erreurs](docs/error-handling.md) | Types d'exceptions, contrat ProblemDetails |
| [Tests](docs/testing.md) | Suites de tests, Testcontainers, couverture |
| [Configuration](docs/configuration.md) | Paramètres, environnements, Docker, build et packages |
| [Conventions](docs/conventions.md) | Organisation du code, nommage, branches et commits |
| [Architecture decision records](docs/adr/README.md) | Pourquoi les grands choix de conception ont été faits (en anglais) |

## Stack technique

| Domaine | Choix |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core Minimal APIs |
| Persistance | EF Core 10, Npgsql, PostgreSQL 17 |
| Validation | FluentValidation 12 |
| Description de l'API | `Microsoft.AspNetCore.OpenApi` |
| Tests | xUnit v3 sur Microsoft.Testing.Platform, Shouldly, NetArchTest, Testcontainers |
| Livraison | Image Docker multi-étapes, Docker Compose, GitHub Actions, Dependabot |

## Intégration continue

Le workflow [CI](.github/workflows/ci.yml) tourne sur les push vers `main` et `develop` et sur les pull requests : restore, build en Release, tous les tests avec couverture Cobertura, puis build de l'image Docker. [Dependabot](.github/dependabot.yml) propose les mises à jour des packages NuGet et des actions GitHub.
