# Configuration

**Français** | [English](en/configuration.md)

## Paramètres de l'application

L'API utilise la chaîne de configuration standard d'ASP.NET Core : `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development), variables d'environnement, puis arguments de ligne de commande.

| Clé | Obligatoire | Source par défaut | Description |
| --- | --- | --- | --- |
| `ConnectionStrings:Database` | Oui | `appsettings.Development.json` (local uniquement) | Chaîne de connexion Npgsql. Le démarrage échoue avec `InvalidOperationException` si elle est absente. |
| `Logging:LogLevel:*` | Non | `appsettings.json` | `Information` par défaut, `Warning` pour `Microsoft.AspNetCore` |
| `Logging:Console:FormatterName` | Non | `appsettings.json` / `.Development.json` | `json` (une ligne JSON par log) ; `simple` en Development |
| `AllowedHosts` | Non | `appsettings.json` | `*` |
| `Authentication:Schemes:Bearer:Authority` | En production | Variables d'environnement | Fournisseur d'identité qui émet les jetons. Voir [Sécurité](security.md) |
| `Authentication:Schemes:Bearer:ValidIssuer` | Oui | `appsettings.Development.json` (`dotnet-user-jwts`) | Émetteur attendu dans les jetons |
| `Authentication:Schemes:Bearer:ValidAudiences` | Oui | `appsettings.Development.json` (`http://localhost:5080`) | Audiences acceptées |
| `Authentication:Claims:UserId` | Oui | `appsettings.json` (`sub`) | Claim du jeton qui porte l'identifiant stable de l'utilisateur. Voir [Changer de serveur d'authentification](security.md#changer-de-serveur-dauthentification) |
| `Authentication:Claims:Permissions` | Oui | `appsettings.json` (`scope`, `scp`) | Claims du jeton qui accordent les permissions (liste, tableau JSON ou chemin `claim.propriété`). Vérifié au démarrage |
| `Cors:AllowedOrigins` | Non | `appsettings.json` (vide) / `.Development.json` | Origines navigateur autorisées |
| `RateLimiting:PermitLimit` | Non | `appsettings.json` (`100`) | Requêtes par client et par fenêtre, entre 1 et 100 000 |
| `RateLimiting:WindowSeconds` | Non | `appsettings.json` (`60`) | Durée de la fenêtre, entre 1 et 3 600 |
| `Outbox:Enabled` | Non | `true` | `false` coupe la livraison des événements entre modules. Voir [Événements entre modules](integration-events.md#réglages) |
| `Outbox:PollingIntervalMilliseconds` | Non | `appsettings.json` (`1000`) | Intervalle de lecture de l'outbox, entre 50 et 60 000 |
| `Outbox:BatchSize` | Non | `appsettings.json` (`20`) | Messages lus par passage, entre 1 et 1 000 |
| `Outbox:MaxAttempts` | Non | `appsettings.json` (`5`) | Tentatives avant abandon d'un message, entre 1 et 100 |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Non | Variables d'environnement | Active l'export OpenTelemetry. Voir [Observabilité](observability.md) |
| `OTEL_SERVICE_NAME` | Non | Variables d'environnement | Nom du service dans l'outil d'observabilité |
| `ASPNETCORE_ENVIRONMENT` | Non | Profil de lancement / Compose | `Development` active OpenAPI et l'application des migrations au démarrage |

Les options typées (`RateLimiting`, `Outbox`) sont validées **au démarrage** (`ValidateDataAnnotations().ValidateOnStart()`) : une valeur invalide arrête l'application avec un message clair, au lieu d'une erreur au premier appel.

Les variables d'environnement utilisent `__` comme séparateur de section :

```bash
export ConnectionStrings__Database="Host=db.internal;Port=5432;Database=orders;Username=orders;Password=..."
```

Les identifiants versionnés dans `appsettings.Development.json` et `deploy/docker-compose.yml` (`lab`/`lab`) ne visent qu'un conteneur local. Ne versionnez jamais de vrais identifiants ; utilisez des variables d'environnement, les user secrets (`dotnet user-secrets`) ou le coffre de secrets de votre plateforme.

## Comportement selon l'environnement

| Comportement | Development | Autres environnements |
| --- | --- | --- |
| Document OpenAPI sur `/openapi/v1.json` | Activé | Désactivé |
| Application des migrations de chaque module au démarrage | Activée | Désactivée (étape du pipeline de déploiement) |
| Format des logs console | `simple` | `json` |
| `/health/live`, `/health/ready` | Activés | Activés |
| Authentification, autorisation, limitation de débit, outbox | Identiques | Identiques |
| Gestion des exceptions et ProblemDetails | Identique | Identique |

## Ports

| Contexte | URL |
| --- | --- |
| `dotnet run` (profil de lancement `http`) | http://localhost:5080 |
| Conteneur (`ASPNETCORE_HTTP_PORTS` par défaut) | 8080 |
| PostgreSQL dans Compose | localhost:5432 |
| Tableau de bord OpenTelemetry dans Compose | http://localhost:18888 (interface), localhost:4317 (réception OTLP) |

## Docker

### Image

[`src/Lab.Api/Dockerfile`](../src/Lab.Api/Dockerfile) est un build multi-étapes : l'étape `sdk:10.0` publie en Release, l'étape finale `aspnet:10.0` ne contient que la sortie publiée et tourne avec l'utilisateur non root `$APP_UID` sur le port 8080. À construire depuis la racine du dépôt :

```bash
docker build -f src/Lab.Api/Dockerfile -t lab-api .
```

[`.dockerignore`](../.dockerignore) exclut du contexte de build les sorties de compilation et les fichiers locaux.

### Compose

[`deploy/docker-compose.yml`](../deploy/docker-compose.yml) définit :

| Service | Image | Notes |
| --- | --- | --- |
| `db` | `postgres:17-alpine` | Base `lab`, utilisateur `lab` ; données dans le volume `db-data` ; health check `pg_isready` |
| `dashboard` | `mcr.microsoft.com/dotnet/aspire-dashboard` | Reçoit et affiche traces, métriques et logs ; port 18888 |
| `api` | Construite depuis le Dockerfile | Attend que `db` soit en bonne santé ; environnement `Development` ; exporte sa télémétrie vers `dashboard` ; lit vos secrets utilisateur pour accepter les jetons `dotnet user-jwts` ; port 8080 |

```bash
docker compose -f deploy/docker-compose.yml up --build      # API + base
docker compose -f deploy/docker-compose.yml up -d db        # base seule
docker compose -f deploy/docker-compose.yml down -v         # arrêter et supprimer les données
```

## Réglages de build

[`Directory.Build.props`](../Directory.Build.props) s'applique à tous les projets :

| Propriété | Valeur |
| --- | --- |
| `TargetFramework` | `net10.0` |
| `LangVersion` | `latest` |
| `Nullable` | `enable` |
| `ImplicitUsings` | `enable` |
| `TreatWarningsAsErrors` | `true` |
| `AnalysisLevel` | `latest` |
| `Deterministic` | `true` |
| `InvariantGlobalization` | `true` |

[`.editorconfig`](../.editorconfig) définit le formatage et la sévérité des analyseurs. Comme les avertissements sont des erreurs, les remarques des analyseurs font échouer le build en local comme en CI.

## Gestion des packages

Les versions sont gérées de façon centralisée dans [`Directory.Packages.props`](../Directory.Packages.props) ([Central Package Management](https://learn.microsoft.com/nuget/consume-packages/central-package-management)). Les fichiers de projet référencent les packages sans version :

```xml
<PackageReference Include="FluentValidation" />
```

Pour ajouter un package, déclarez son `PackageVersion` dans le groupe correspondant de `Directory.Packages.props`, puis référencez-le depuis le projet.

`CentralPackageTransitivePinningEnabled` est activé : une version déclarée dans `Directory.Packages.props` s'impose aussi quand le package n'arrive que comme dépendance d'un autre. C'est ainsi qu'une faille dans une dépendance transitive se corrige sans attendre la bibliothèque qui l'apporte. Exemple dans le fichier : `Microsoft.Bcl.Cryptography`, apporté en version vulnérable par la pile JWT et fixé à une version corrigée. Comme les avertissements de sécurité NuGet (`NU1903`) sont des erreurs, une dépendance vulnérable fait échouer le build. [Dependabot](../.github/dependabot.yml) propose des mises à jour NuGet groupées chaque semaine et des mises à jour GitHub Actions chaque mois.

## SDK

[`global.json`](../global.json) fixe le SDK à `10.0.100` avec `rollForward: latestFeature`, et choisit Microsoft.Testing.Platform comme runner de `dotnet test`.
