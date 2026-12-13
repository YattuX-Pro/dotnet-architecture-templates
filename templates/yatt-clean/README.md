# API Clean Architecture

**Français** | [English](README.en.md)

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)

API HTTP en .NET 10 organisée en Clean Architecture, avec des cas d'utilisation de type CQRS, un médiateur sans dépendance externe et des règles d'architecture vérifiées automatiquement. Cette solution est générée par le template `yatt-clean` du package [Yatt.Templates](https://www.nuget.org/packages/Yatt.Templates).

```bash
dotnet new install Yatt.Templates
dotnet new yatt-clean -o Contoso.Orders
```

Pas sûr que ce soit le bon template ? Le guide [Choisir une architecture](https://github.com/YattuX-Pro/dotnet-architecture-templates/blob/main/docs/choosing-an-architecture.md) compare `yatt-clean`, `yatt-vsa` et `yatt-modulith` : quand choisir chacun, ses compromis, et comment passer de l'un à l'autre.

## Fonctionnalités

- **Clean Architecture** en cinq projets (Domain, Application, Infrastructure, Identity, Api), avec une règle de dépendance vérifiée par les tests.
- **Authentification** : comptes ASP.NET Core Identity dans un projet `Identity` dédié (schéma PostgreSQL `identity`), jetons JWT, endpoints `/auth/register`, `/auth/login`, `/auth/me`, `ICurrentUser` pour les handlers, verrouillage après 5 échecs.
- **Vertical slices** : chaque cas d'utilisation vit dans `Features/<Feature>/Commands|Queries/<CasDUtilisation>/` avec son message, son handler, son validateur et sa réponse.
- **Médiateur maison** (`ISender`) avec un pipeline ordonné de behaviors : journalisation structurée et FluentValidation inclus. Aucune dépendance à MediatR.
- **Contrat d'erreur uniforme** : exceptions typées traduites en `ProblemDetails` RFC 9457 (400, 401, 404, 409, 500), avec `instance` et `traceId` dans chaque réponse.
- **Migrations EF Core** pour chaque `DbContext`, appliquées au démarrage en Development, et un test qui échoue si le modèle change sans migration.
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
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/Contoso.Orders.Api   # une fois
dotnet run --project src/Contoso.Orders.Api        # http://localhost:5080
```

Compiler et tester :

```bash
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

Des requêtes prêtes à l'emploi se trouvent dans `src/<Nom>.Api/<Nom>.Api.http`. Voir [Démarrage](docs/getting-started.md) pour les premières étapes après la génération (remplacer l'entité d'exemple, refaire la migration initiale).

## Architecture

```mermaid
flowchart LR
    Api["Api<br/>Minimal APIs, gestionnaires d'exceptions,<br/>OpenAPI, health checks"] --> Application
    Api --> Infrastructure
    Api --> Identity
    Identity["Identity<br/>ASP.NET Core Identity,<br/>émission des JWT"] --> Application
    Infrastructure["Infrastructure<br/>EF Core, PostgreSQL,<br/>Unit of Work, dépôts"] --> Application
    Application["Application<br/>ISender, pipeline behaviors,<br/>Features (commandes, requêtes)"] --> Domain
    Infrastructure -.->|"implémente les ports"| Domain
    Domain["Domain<br/>entités, règles métier,<br/>ports, exceptions — aucun package"]
```

Une requête arrive sur un endpoint, qui ne connaît que `ISender`. Le sender fait passer le message par le pipeline (`LoggingBehavior` → `ValidationBehavior`), puis par son unique handler. Les handlers travaillent avec les entités du domaine et `IUnitOfWork` ; toute exception qu'ils lèvent est traduite en réponse `ProblemDetails` par la couche Api.

Détails, diagrammes de séquence et règles de dépendance : [docs/architecture.md](docs/architecture.md).

## Structure du projet

```
├── src/
│   ├── Lab.Domain/             Entités, règles métier, ports (IUnitOfWork, dépôts), exceptions
│   ├── Lab.Application/        Médiateur, pipeline behaviors, Features/<Feature>/Commands|Queries
│   ├── Lab.Infrastructure/     DbContext EF Core, configurations, dépôts, Unit of Work, migrations
│   ├── Lab.Identity/           ASP.NET Core Identity, IdentityDbContext et ses migrations, JWT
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

Guide complet, y compris un nouvel agrégat avec son dépôt : [docs/adding-a-feature.md](docs/adding-a-feature.md).

## Documentation

| Sujet | Description |
| --- | --- |
| [Démarrage](docs/getting-started.md) | Installer, générer, lancer, premières étapes sur une nouvelle solution |
| [Architecture](docs/architecture.md) | Couches, règle de dépendance, parcours d'une requête, conventions de dossiers |
| [Médiateur et pipeline](docs/mediator-and-pipeline.md) | `ISender`, handlers, behaviors, validation, écrire un nouveau behavior |
| [Ajouter une feature](docs/adding-a-feature.md) | Pas à pas : commandes, requêtes, validateurs, endpoints, tests |
| [Gestion des erreurs](docs/error-handling.md) | Types d'exceptions, contrat ProblemDetails, niveaux de log |
| [Authentification](docs/authentication.md) | Comptes, JWT, endpoints `/auth`, clé de signature, protéger un endpoint |
| [Persistance](docs/persistence.md) | Unit of Work, dépôts, configuration EF Core, transactions, migrations |
| [Tests](docs/testing.md) | Suites de tests, faux, Testcontainers, couverture |
| [Configuration](docs/configuration.md) | Paramètres, environnements, Docker, build et gestion des packages |
| [Conventions](docs/conventions.md) | Organisation du code, nommage, branches et commits |
| [Architecture decision records](docs/adr/README.md) | Pourquoi les grands choix de conception ont été faits (en anglais) |

## Stack technique

| Domaine | Choix |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core Minimal APIs |
| Persistance | EF Core 10, Npgsql, PostgreSQL 17 |
| Validation | FluentValidation 12 |
| Mapping | Mapster 10 |
| Authentification | ASP.NET Core Identity, JWT Bearer |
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

Voir [docs/testing.md](docs/testing.md).

## Intégration continue

Le workflow [CI](.github/workflows/ci.yml) tourne sur les push vers `main` et `develop` et sur les pull requests : restore, build en Release, tous les tests avec couverture Cobertura, puis build de l'image Docker. [Dependabot](.github/dependabot.yml) propose les mises à jour des packages NuGet et des actions GitHub.
