# .NET Clean Architecture Template

[English](README.md) | **Français**

[![CI](https://github.com/YattuX-Pro/dotnet-clean-architecture-template/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/YattuX-Pro/dotnet-clean-architecture-template/actions/workflows/ci.yml)
[![Template package](https://github.com/YattuX-Pro/dotnet-clean-architecture-template/actions/workflows/template-package.yml/badge.svg?branch=main)](https://github.com/YattuX-Pro/dotnet-clean-architecture-template/actions/workflows/template-package.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

Un template `dotnet new` prêt pour la production, pour construire des API HTTP en .NET 10 avec la Clean Architecture, des cas d'utilisation de type CQRS, un médiateur sans dépendance externe et des règles d'architecture vérifiées automatiquement.

```bash
dotnet new install Yatt.Templates
dotnet new yatt-clean -o Contoso.Orders
```

## Fonctionnalités

- **Clean Architecture** en quatre projets (Domain, Application, Infrastructure, Api), avec une règle de dépendance vérifiée par les tests.
- **Vertical slices** : chaque cas d'utilisation vit dans `Features/<Feature>/Commands|Queries/<CasDUtilisation>/` avec son message, son handler, son validateur et sa réponse.
- **Médiateur maison** (`ISender`) avec un pipeline ordonné de behaviors : journalisation structurée et FluentValidation inclus. Aucune dépendance à MediatR.
- **Contrat d'erreur uniforme** : exceptions typées traduites en `ProblemDetails` RFC 9457 (400, 404, 409, 500), avec `instance` et `traceId` dans chaque réponse.
- **Unit of Work** sur EF Core et PostgreSQL : les dépôts préparent les modifications, un seul `SaveChangesAsync` par cas d'utilisation, transactions explicites si nécessaire.
- **Mapster** sans aucune configuration par feature, protégé par un test de convention.
- **Trois suites de tests** : unitaires, d'architecture (NetArchTest) et d'intégration (WebApplicationFactory + Testcontainers).
- **Socle d'ingénierie** : Central Package Management, types référence nullables, avertissements traités comme erreurs, derniers analyseurs, Dockerfile, Docker Compose, CI GitHub Actions et Dependabot.

## Démarrage rapide

**Prérequis :** [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) et Docker (pour PostgreSQL et les tests d'intégration).

```bash
# Installer le template (une fois par machine)
dotnet new install Yatt.Templates

# Créer une solution ; le nom remplace le préfixe « Lab. » dans les projets, dossiers et namespaces
dotnet new yatt-clean -o Contoso.Orders
cd Contoso.Orders

# Lancer l'API et PostgreSQL dans des conteneurs
docker compose -f deploy/docker-compose.yml up --build
# API : http://localhost:8080   OpenAPI : /openapi/v1.json   Santé : /health
```

Pour lancer l'API depuis votre IDE ou la ligne de commande, avec seulement la base dans Docker :

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Contoso.Orders.Api        # http://localhost:5080
```

Compiler et tester :

```bash
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

Des requêtes prêtes à l'emploi se trouvent dans `src/<Nom>.Api/<Nom>.Api.http`. Voir [Démarrage](docs/fr/getting-started.md) pour les premières étapes après la génération (remplacer l'entité d'exemple, ajouter la première migration).

## Architecture

```mermaid
flowchart LR
    Api["Api<br/>Minimal APIs, gestionnaires d'exceptions,<br/>OpenAPI, health checks"] --> Application
    Api --> Infrastructure
    Infrastructure["Infrastructure<br/>EF Core, PostgreSQL,<br/>Unit of Work, dépôts"] --> Application
    Application["Application<br/>ISender, pipeline behaviors,<br/>Features (commandes, requêtes)"] --> Domain
    Infrastructure -.->|"implémente les ports"| Domain
    Domain["Domain<br/>entités, règles métier,<br/>ports, exceptions — aucun package"]
```

Une requête arrive sur un endpoint, qui ne connaît que `ISender`. Le sender fait passer le message par le pipeline (`LoggingBehavior` → `ValidationBehavior`), puis par son unique handler. Les handlers travaillent avec les entités du domaine et `IUnitOfWork` ; toute exception qu'ils lèvent est traduite en réponse `ProblemDetails` par la couche Api.

Détails, diagrammes de séquence et règles de dépendance : [docs/fr/architecture.md](docs/fr/architecture.md).

## Structure du projet

```
├── src/
│   ├── Lab.Domain/             Entités, règles métier, ports (IUnitOfWork, dépôts), exceptions
│   ├── Lab.Application/        Médiateur, pipeline behaviors, Features/<Feature>/Commands|Queries
│   ├── Lab.Infrastructure/     DbContext EF Core, configurations, dépôts, Unit of Work
│   └── Lab.Api/                Composition root, endpoints, gestionnaires d'exceptions, Dockerfile
├── tests/
│   ├── Lab.UnitTests/          Domaine et handlers, faux en mémoire, sans base
│   ├── Lab.ArchitectureTests/  Dépendances entre couches et conventions de dossiers et de noms
│   └── Lab.IntegrationTests/   Pipeline HTTP complet contre PostgreSQL (Testcontainers)
├── deploy/docker-compose.yml   API + PostgreSQL pour l'exécution locale
├── docs/                       Documentation de référence et ADR
├── Directory.Build.props       Réglages de build communs
└── Directory.Packages.props    Versions centralisées des packages
```

`Lab` est le nom générique du template. Dans une solution générée, il devient le nom passé à `-n`/`-o`.

## Ajouter une feature

Un cas d'utilisation, c'est un dossier. Pour une commande `RenameItem` :

```
src/Lab.Application/Features/Items/Commands/RenameItem/
├── RenameItemCommand.cs            record RenameItemCommand(...) : IRequest<RenameItemResponse>
├── RenameItemCommandHandler.cs     IRequestHandler<RenameItemCommand, RenameItemResponse>
├── RenameItemCommandValidator.cs   AbstractValidator<RenameItemCommand> (facultatif)
└── RenameItemResponse.cs           mêmes noms de propriétés que l'entité ; Mapster sans configuration
```

Ajoutez ensuite un endpoint qui appelle `sender.SendAsync(...)`. Handlers et validateurs sont enregistrés automatiquement, et le pipeline s'applique sans rien brancher. Les tests d'architecture font échouer le build si un type est dans le mauvais dossier, si un message a zéro ou plusieurs handlers, ou si un handler injecte un dépôt au lieu de `IUnitOfWork`.

Guide complet, y compris un nouvel agrégat avec son dépôt : [docs/fr/adding-a-feature.md](docs/fr/adding-a-feature.md).

## Documentation

| Sujet | Description |
| --- | --- |
| [Démarrage](docs/fr/getting-started.md) | Installer, générer, lancer, premières étapes sur une nouvelle solution |
| [Architecture](docs/fr/architecture.md) | Couches, règle de dépendance, parcours d'une requête, conventions de dossiers |
| [Médiateur et pipeline](docs/fr/mediator-and-pipeline.md) | `ISender`, handlers, behaviors, validation, écrire un nouveau behavior |
| [Ajouter une feature](docs/fr/adding-a-feature.md) | Pas à pas : commandes, requêtes, validateurs, endpoints, tests |
| [Gestion des erreurs](docs/fr/error-handling.md) | Types d'exceptions, contrat ProblemDetails, niveaux de log |
| [Persistance](docs/fr/persistence.md) | Unit of Work, dépôts, configuration EF Core, transactions, migrations |
| [Tests](docs/fr/testing.md) | Suites de tests, faux, Testcontainers, couverture |
| [Configuration](docs/fr/configuration.md) | Paramètres, environnements, Docker, build et gestion des packages |
| [Packaging du template](docs/fr/template-packaging.md) | `template.json`, packaging, test local, publication sur NuGet |
| [Conventions](docs/fr/conventions.md) | Organisation du code, nommage, branches et commits |
| [Architecture decision records](docs/adr/README.md) | Pourquoi les grands choix de conception ont été faits (en anglais) |

## Stack technique

| Domaine | Choix |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core Minimal APIs |
| Persistance | EF Core 10, Npgsql, PostgreSQL 17 |
| Validation | FluentValidation 12 |
| Mapping | Mapster 10 |
| Description de l'API | `Microsoft.AspNetCore.OpenApi` |
| Tests | xUnit v3 sur Microsoft.Testing.Platform, Shouldly, NetArchTest, Testcontainers |
| Livraison | Image Docker multi-étapes, Docker Compose, GitHub Actions, Dependabot |

## Tests

```bash
dotnet test --solution Lab.slnx
```

| Suite | Périmètre | Docker requis |
| --- | --- | --- |
| `Lab.UnitTests` | Règles du domaine, handlers, behaviors, sender, conventions de mapping | Non |
| `Lab.ArchitectureTests` | Dépendances entre couches, conventions de dossiers, règles du médiateur et du Unit of Work | Non |
| `Lab.IntegrationTests` | Endpoints HTTP, contrat d'erreur, Unit of Work contre un vrai PostgreSQL | Oui, pour les tests basés sur Testcontainers |

Voir [docs/fr/testing.md](docs/fr/testing.md).

## Intégration continue

| Workflow | Déclencheur | Rôle |
| --- | --- | --- |
| [CI](.github/workflows/ci.yml) | Push sur `main`/`develop`, pull requests | Restore, build (Release), tous les tests avec couverture Cobertura, build de l'image Docker |
| [Template package](.github/workflows/template-package.yml) | Push, pull requests, tags `v*.*.*` | Package `Yatt.Templates`, génère une solution avec, la compile et la teste, publie sur nuget.org sur les tags |

Le workflow du template package est exclu des solutions générées ; le workflow CI y est inclus.

## Contribuer

Les contributions sont les bienvenues. Lisez [CONTRIBUTING.md](CONTRIBUTING.md) pour le modèle de branches, les conventions de commit et les vérifications qu'une pull request doit passer.

## Licence

Publié sous [licence MIT](LICENSE).
