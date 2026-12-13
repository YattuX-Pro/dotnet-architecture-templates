# API Vertical Slice Architecture

**Français** | [English](README.en.md)

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)

API HTTP en .NET 10 organisée en Vertical Slice Architecture : chaque cas d'utilisation vit dans son dossier, de la route HTTP à la base de données, avec un fichier par type (pattern CQRS), et ne dépend d'aucun autre. Cette solution est générée par le template `yatt-vsa` du package [Yatt.Templates](https://www.nuget.org/packages/Yatt.Templates).

```bash
dotnet new install Yatt.Templates
dotnet new yatt-vsa -o Contoso.Orders
```

Pas sûr que ce soit le bon template ? Le guide [Choisir une architecture](https://github.com/YattuX-Pro/dotnet-architecture-templates/blob/main/docs/choosing-an-architecture.md) compare `yatt-clean`, `yatt-vsa` et `yatt-modulith` : quand choisir chacun, ses compromis, et comment passer de l'un à l'autre.

## Fonctionnalités

- **Une slice par cas d'utilisation** : le dossier `Features/<Feature>/<Cas>/` contient un fichier par type : `<Cas>Command.cs` ou `<Cas>Query.cs`, `<Cas>Response.cs`, `<Cas>Validator.cs`, `<Cas>Handler.cs` et `<Cas>Endpoint.cs`. Ajouter une slice ne modifie aucun autre fichier.
- **Accès direct aux données** : les handlers utilisent `AppDbContext` (EF Core, PostgreSQL), avec projections et `AsNoTracking` pour les lectures. Ni dépôt ni Unit of Work. Migrations EF Core versionnées, reprise automatique sur erreur transitoire, unicité garantie par index, listes paginées.
- **Médiateur maison** (`ISender`) avec un pipeline de behaviors : journalisation structurée et FluentValidation. Aucune dépendance à MediatR.
- **Domaine protégé** : les règles métier restent dans les entités de `Domain/`, sans EF Core ni ASP.NET Core.
- **Contrat d'erreur uniforme** : exceptions typées traduites en `ProblemDetails` RFC 9457 (400, 404, 409, 500), avec `instance` et `traceId`.
- **Sécurité par défaut** : jetons JWT vérifiés (`dotnet user-jwts` en local, votre fournisseur d'identité en production), autorisation par permission sur les écritures, utilisateur courant via `ICurrentUser`, limitation de débit avec 429 ProblemDetails, CORS fermé sauf origines listées.
- **Indépendant du serveur d'authentification** : toute la sécurité est dans `Common/Security`. Keycloak, Entra ID, Auth0, Okta ou tout serveur OpenID Connect se branchent par configuration (`Authentication:Claims`), sans changer le code.
- **Observabilité** : traces, métriques et logs OpenTelemetry exportés en OTLP, logs JSON en production, sondes `/health/live` et `/health/ready` séparées.
- **Règles d'architecture vérifiées** : une slice ne dépend d'aucune autre, structure et nommage des slices, un type par fichier, dossiers de `Common/`, sécurité limitée à `Common/Security`.
- **Trois suites de tests** : unitaires, d'architecture (NetArchTest) et d'intégration (WebApplicationFactory + Testcontainers).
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

# Un jeton pour les écritures (permission items:write)
dotnet user-jwts create --project src/Lab.Api --scope items:write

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
        L["ListItems<br/>endpoint, requête paginée, handler"]
    end
    Features --> Domain["Domain<br/>entités et règles métier"]
    Features --> Common["Common<br/>ISender, behaviors, endpoints, erreurs,<br/>AppDbContext, sécurité, observabilité"]
    Common --> Domain
```

Une requête arrive sur l'endpoint de la slice, qui envoie le message à `ISender`. Le message traverse le pipeline (`LoggingBehavior` → `ValidationBehavior`) puis son handler, qui travaille avec les entités et `AppDbContext`. Les slices ne se connaissent pas entre elles.

Détails : [docs/architecture.md](docs/architecture.md).

## Structure du projet

```
├── src/Lab.Api/
│   ├── Features/<Feature>/<Cas>/   Une slice : endpoint, message, validateur, handler, réponse
│   ├── Domain/                     Entités et règles métier
│   ├── Common/                     Médiateur, behaviors, endpoints, exceptions, persistance et migrations,
│   │                               pagination, sécurité, limitation de débit, observabilité
│   └── Program.cs                  Composition root
├── tests/
│   ├── Lab.UnitTests/              Entités, validateurs, behaviors, médiateur
│   ├── Lab.ArchitectureTests/      Isolation et structure des slices, un type par fichier, sécurité
│   └── Lab.IntegrationTests/       Slices de bout en bout contre PostgreSQL (Testcontainers), sécurité, santé
├── deploy/docker-compose.yml       API + PostgreSQL + tableau de bord OpenTelemetry pour l'exécution locale
└── docs/                           Documentation de référence et ADR
```

`Lab` est le nom générique du template. Dans une solution générée, il devient le nom passé à `-n`/`-o`.

## Ajouter une feature

Créez le dossier `src/Lab.Api/Features/Items/RenameItem/` avec un fichier par type : `RenameItemCommand.cs`, `RenameItemResponse.cs`, `RenameItemValidator.cs`, `RenameItemHandler.cs` et `RenameItemEndpoint.cs`. C'est tout : l'endpoint, le handler et le validateur sont découverts au démarrage. Guide complet : [docs/adding-a-feature.md](docs/adding-a-feature.md).

## Documentation

| Sujet | Description |
| --- | --- |
| [Démarrage](docs/getting-started.md) | Installer, générer, lancer, premières étapes |
| [Architecture](docs/architecture.md) | Anatomie d'une slice, partage de code, pipeline, règles vérifiées |
| [Ajouter une feature](docs/adding-a-feature.md) | Nouvelle slice, nouvelle feature avec son entité |
| [Persistance](docs/persistence.md) | `AppDbContext` dans les handlers, transactions, pagination, migrations |
| [Sécurité](docs/security.md) | Jetons JWT, permissions, changer de serveur d'authentification, limitation de débit, CORS |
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
| Persistance | EF Core 10, Npgsql, PostgreSQL 17 |
| Validation | FluentValidation 12 |
| Sécurité | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`), rate limiting ASP.NET Core |
| Observabilité | OpenTelemetry (OTLP), tableau de bord Aspire en local |
| Description de l'API | `Microsoft.AspNetCore.OpenApi` |
| Tests | xUnit v3 sur Microsoft.Testing.Platform, Shouldly, NetArchTest, Testcontainers |
| Livraison | Image Docker multi-étapes, Docker Compose, GitHub Actions, Dependabot |

## Intégration continue

Le workflow [CI](.github/workflows/ci.yml) tourne sur les push vers `main` et `develop` et sur les pull requests : restore, build en Release, tous les tests avec couverture Cobertura, puis build de l'image Docker. [Dependabot](.github/dependabot.yml) propose les mises à jour des packages NuGet et des actions GitHub.
