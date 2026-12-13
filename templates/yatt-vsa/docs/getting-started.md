# Démarrage

**Français** | [English](en/getting-started.md)

## Prérequis

| Outil | Version | Utilisé pour |
| --- | --- | --- |
| SDK .NET | 10.0.100 ou une feature band plus récente (voir [`global.json`](../global.json)) | Build, exécution, tests |
| Docker | Docker Engine ou Docker Desktop récent | PostgreSQL en local, Testcontainers dans les tests d'intégration, image conteneur |
| `dotnet-ef` | 10.x | Création des migrations EF Core : `dotnet tool install --global dotnet-ef` |

## Créer une solution

```bash
dotnet new install Yatt.Templates
dotnet new yatt-vsa -o Contoso.Orders
```

La valeur de `-n` (ou de `-o` si `-n` est absent) remplace le préfixe `Lab.` dans le fichier de solution, les noms de projets, les noms de dossiers et les namespaces. Les caractères autres que les lettres, les chiffres, `_` et `.` sont remplacés par `_`.

## Lancer en local

### Tout en conteneurs

```bash
docker compose -f deploy/docker-compose.yml up --build
```

| Endpoint | URL |
| --- | --- |
| API | http://localhost:8080 |
| Document OpenAPI | http://localhost:8080/openapi/v1.json |
| Sondes de santé | http://localhost:8080/health/live, http://localhost:8080/health/ready |
| Tableau de bord OpenTelemetry (traces, métriques, logs) | http://localhost:18888 |

### API sur la machine, base dans Docker

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Lab.Api
```

Le profil de lancement `http` écoute sur http://localhost:5080 et utilise la chaîne de connexion de `appsettings.Development.json`, qui correspond à la base Compose. Les migrations s'appliquent au démarrage.

### Essayer les endpoints

Les lectures sont publiques. Les écritures exigent un jeton portant le scope `items:write` ; en local, `dotnet user-jwts` en crée un (voir [Sécurité](security.md#en-local--dotnet-user-jwts)) :

```bash
dotnet user-jwts create --project src/Lab.Api --scope items:write    # affiche le jeton

curl -i -X POST http://localhost:5080/items \
  -H "Authorization: Bearer <jeton>" \
  -H "Content-Type: application/json" \
  -d '{ "title": "Premier élément" }'

curl -i "http://localhost:5080/items?page=1&pageSize=20"
```

[`src/Lab.Api/Lab.Api.http`](../src/Lab.Api/Lab.Api.http) contient une requête pour chaque scénario d'exemple (201, 400, 401, 404, 409, liste, santé) : collez le jeton dans sa variable `@token`.

## Premières étapes sur une nouvelle solution

1. **Remplacer l'exemple.** L'entité `Item` et les slices `CreateItem` / `GetItem` / `ListItems` montrent chaque convention de bout en bout. Remplacez-les par votre premier cas d'utilisation en suivant [Ajouter une feature](adding-a-feature.md), puis supprimez les tests et requêtes correspondants.
2. **Repartir d'une migration initiale.** Une fois votre modèle en place, supprimez le dossier `Common/Persistence/Migrations` et générez votre propre `InitialCreate`. Voir [Persistance › Migrations](persistence.md#migrations).
3. **Brancher votre fournisseur d'identité.** Renseignez `Authentication:Schemes:Bearer` (autorité, audience) et renommez les scopes de [`AuthorizationPolicies`](../src/Lab.Api/Common/Security/AuthorizationPolicies.cs). Voir [Sécurité](security.md).
4. **Revoir la configuration.** Les identifiants de `appsettings.Development.json` et `deploy/docker-compose.yml` ne servent qu'en local ; ajustez la limite de débit et les origines CORS. Voir [Configuration](configuration.md).
5. **Brancher la télémétrie** sur votre outil avec `OTEL_EXPORTER_OTLP_ENDPOINT`. Voir [Observabilité](observability.md).
6. **Adapter le README** pour décrire votre service, et documenter les décisions importantes sous forme d'ADR dans [`docs/adr`](adr/README.md).
7. **Adapter les messages destinés aux utilisateurs.** Les messages de validation et d'erreur de l'exemple sont en français.
