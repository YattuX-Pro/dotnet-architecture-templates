# Configuration

**Français** | [English](en/configuration.md)

## Paramètres de l'application

L'API utilise la chaîne de configuration standard d'ASP.NET Core : `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development), variables d'environnement, puis arguments de ligne de commande.

| Clé | Obligatoire | Source par défaut | Description |
| --- | --- | --- | --- |
| `ConnectionStrings:Database` | Oui | `appsettings.Development.json` (local uniquement) | Chaîne de connexion Npgsql. Le démarrage échoue avec `InvalidOperationException` si elle est absente. |
| `Jwt:SigningKey` | Oui | Aucune : user secrets en local, variable d'environnement ou coffre ailleurs | Clé HMAC des JWT, au moins 32 octets. Le démarrage échoue si elle manque. Voir [Authentification](authentication.md#configuration). |
| `Jwt:Issuer`, `Jwt:Audience` | Oui | `appsettings.json` (`lab-api`) | Émetteur et destinataire des jetons |
| `Jwt:AccessTokenLifetime` | Non | `appsettings.json` (`00:15:00`) | Durée de vie d'un jeton |
| `Logging:LogLevel:*` | Non | `appsettings.json` | `Information` par défaut, `Warning` pour `Microsoft.AspNetCore` |
| `AllowedHosts` | Non | `appsettings.json` | `*` |
| `ASPNETCORE_ENVIRONMENT` | Non | Profil de lancement / Compose | `Development` active OpenAPI et l'application des migrations |

Les variables d'environnement utilisent `__` comme séparateur de section :

```bash
export ConnectionStrings__Database="Host=db.internal;Port=5432;Database=orders;Username=orders;Password=..."
```

Les identifiants versionnés dans `appsettings.Development.json` et `deploy/docker-compose.yml` (`lab`/`lab`) ne visent qu'un conteneur local. Ne versionnez jamais de vrais identifiants ; utilisez des variables d'environnement, les user secrets (`dotnet user-secrets`) ou le coffre de secrets de votre plateforme.

## Comportement selon l'environnement

| Comportement | Development | Autres environnements |
| --- | --- | --- |
| Document OpenAPI sur `/openapi/v1.json` | Activé | Désactivé |
| Application des migrations EF Core au démarrage | Activée | Désactivée |
| User secrets (`Jwt:SigningKey`) | Lus | Ignorés |
| `/health` | Activé | Activé |
| Gestion des exceptions et ProblemDetails | Identique | Identique |

## Ports

| Contexte | URL |
| --- | --- |
| `dotnet run` (profil de lancement `http`) | http://localhost:5080 |
| Conteneur (`ASPNETCORE_HTTP_PORTS` par défaut) | 8080 |
| PostgreSQL dans Compose | localhost:5432 |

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
| `api` | Construite depuis le Dockerfile | Attend que `db` soit en bonne santé ; environnement `Development` ; clé JWT de démonstration ; port 8080 |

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

Pour ajouter un package, déclarez son `PackageVersion` dans le groupe correspondant de `Directory.Packages.props`, puis référencez-le depuis le projet. [Dependabot](../.github/dependabot.yml) propose des mises à jour NuGet groupées chaque semaine et des mises à jour GitHub Actions chaque mois.

## SDK

[`global.json`](../global.json) fixe le SDK à `10.0.100` avec `rollForward: latestFeature`, et choisit Microsoft.Testing.Platform comme runner de `dotnet test`.
