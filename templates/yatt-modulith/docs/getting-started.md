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
dotnet new yatt-modulith -o Contoso.Orders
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

Le profil de lancement `http` écoute sur http://localhost:5080 et utilise la chaîne de connexion de `appsettings.Development.json`, qui correspond à la base Compose. Les migrations de chaque module s'appliquent au démarrage.

### Essayer les endpoints

Les lectures sont publiques. Les écritures exigent un jeton portant le scope du module : `catalog:write` pour créer un article, `orders:write` pour passer une commande. En local, `dotnet user-jwts` en crée un (voir [Sécurité](security.md#en-local--dotnet-user-jwts)) :

```bash
dotnet user-jwts create --project src/Lab.Api --scope catalog:write --scope orders:write    # affiche le jeton

curl -i -X POST http://localhost:5080/catalog/items \
  -H "Authorization: Bearer <jeton>" \
  -H "Content-Type: application/json" \
  -d '{ "title": "Premier article" }'

curl -i "http://localhost:5080/catalog/items?page=1&pageSize=20"
```

[`src/Lab.Api/Lab.Api.http`](../src/Lab.Api/Lab.Api.http) enchaîne les scénarios d'exemple : créer un article, le commander, voir sa quantité commandée augmenter (par l'événement `OrderPlacedIntegrationEvent`), puis les cas d'erreur (400, 401, 404, 409). Collez le jeton dans sa variable `@token`.

## Premières étapes sur une nouvelle solution

1. **Remplacer l'exemple.** Les modules `Catalog` et `Orders` montrent chaque convention de bout en bout, y compris l'appel d'un module à un autre. Renommez-les ou remplacez-les par vos propres modules en suivant [Ajouter une feature](adding-a-feature.md), puis supprimez les tests et requêtes correspondants.
2. **Repartir de migrations initiales.** Une fois vos modèles en place, supprimez le dossier `Persistence/Migrations` de chaque module et générez son propre `InitialCreate`. Voir [Persistance › Migrations](persistence.md#migrations).
3. **Brancher votre fournisseur d'identité.** Renseignez `Authentication:Schemes:Bearer` (autorité, audience) et renommez les scopes des classes `<Nom>Permissions` de chaque module. Voir [Sécurité](security.md).
4. **Revoir la configuration.** Les identifiants de `appsettings.Development.json` et `deploy/docker-compose.yml` ne servent qu'en local ; ajustez la limite de débit, les origines CORS et les réglages de l'outbox. Voir [Configuration](configuration.md).
5. **Brancher la télémétrie** sur votre outil avec `OTEL_EXPORTER_OTLP_ENDPOINT`. Voir [Observabilité](observability.md).
6. **Adapter le README** pour décrire votre service, et documenter les décisions importantes sous forme d'ADR dans [`docs/adr`](adr/README.md).
7. **Adapter les messages destinés aux utilisateurs.** Les messages de validation et d'erreur de l'exemple sont en français.
