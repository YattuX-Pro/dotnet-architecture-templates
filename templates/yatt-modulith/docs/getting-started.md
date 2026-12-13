# Démarrage

**Français** | [English](en/getting-started.md)

## Prérequis

| Outil | Version | Utilisé pour |
| --- | --- | --- |
| SDK .NET | 10.0.100 ou une feature band plus récente (voir [`global.json`](../global.json)) | Build, exécution, tests |
| Docker | Docker Engine ou Docker Desktop récent | PostgreSQL en local, Testcontainers dans les tests d'intégration, image conteneur |
| `dotnet-ef` (facultatif) | 10.x | Création des migrations EF Core : `dotnet tool install --global dotnet-ef` |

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
| Health check | http://localhost:8080/health |

### API sur la machine, base dans Docker

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Lab.Api
```

Le profil de lancement `http` écoute sur http://localhost:5080 et utilise la chaîne de connexion de `appsettings.Development.json`, qui correspond à la base Compose.

### Essayer les endpoints

[`src/Lab.Api/Lab.Api.http`](../src/Lab.Api/Lab.Api.http) enchaîne les scénarios d'exemple : créer un article, le commander, puis les cas d'erreur (400, 404).

```bash
curl -i -X POST http://localhost:5080/catalog/items \
  -H "Content-Type: application/json" \
  -d '{ "title": "First item" }'
```

## Premières étapes sur une nouvelle solution

1. **Remplacer l'exemple.** Les modules `Catalog` et `Orders` montrent chaque convention de bout en bout, y compris l'appel d'un module à un autre. Renommez-les ou remplacez-les par vos propres modules en suivant [Ajouter une feature](adding-a-feature.md), puis supprimez les tests et requêtes correspondants.
2. **Passer aux migrations.** En Development, les tables de chaque module sont créées au démarrage. Une fois votre modèle en place, ajoutez la première migration de chaque module et retirez l'appel à `InitializeModuleDatabasesAsync` de `Program.cs`. Voir [Persistance › Migrations](persistence.md#migrations).
3. **Revoir la configuration.** Les identifiants de `appsettings.Development.json` et `deploy/docker-compose.yml` ne servent qu'en local. Voir [Configuration](configuration.md).
4. **Adapter le README** pour décrire votre service, et documenter les décisions importantes sous forme d'ADR dans [`docs/adr`](adr/README.md).
5. **Adapter les messages destinés aux utilisateurs.** Les messages de validation et d'erreur de l'exemple sont en français.
