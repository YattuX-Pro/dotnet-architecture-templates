# Démarrage

[English](../getting-started.md) | **Français**

## Prérequis

| Outil | Version | Utilisé pour |
| --- | --- | --- |
| SDK .NET | 10.0.100 ou une feature band plus récente (voir [`global.json`](../../global.json)) | Build, exécution, tests |
| Docker | Docker Engine ou Docker Desktop récent | PostgreSQL en local, Testcontainers dans les tests d'intégration, image conteneur |
| `dotnet-ef` (facultatif) | 10.x | Création des migrations EF Core : `dotnet tool install --global dotnet-ef` |

## Créer une solution

### Depuis le template NuGet (recommandé)

```bash
dotnet new install Yatt.Templates
dotnet new yatt-clean -o Contoso.Orders
```

La valeur de `-n` (ou de `-o` si `-n` est absent) remplace le préfixe `Lab.` dans le fichier de solution, les noms de projets, les noms de dossiers et les namespaces. Les caractères autres que les lettres, les chiffres, `_` et `.` sont remplacés par `_`.

| Commande | Rôle |
| --- | --- |
| `dotnet new update` | Met à jour les templates installés vers leur dernière version publiée |
| `dotnet new uninstall Yatt.Templates` | Désinstalle le package de templates |

### Depuis le dépôt template GitHub

Utilisez **Use this template** sur GitHub, clonez le nouveau dépôt, puis renommez la solution :

```bash
./scripts/rename.sh ContosoOrders
```

Le script exige un nom en PascalCase sans point. Il réécrit les références `Lab.<Couche>` dans les fichiers suivis et renomme les projets, dossiers et la solution avec `git mv`. Le template NuGet reste la voie recommandée : il accepte les noms avec des points et ne laisse aucun script dans le dépôt généré.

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

Le conteneur de l'API tourne avec `ASPNETCORE_ENVIRONMENT=Development` : le document OpenAPI est exposé et le schéma de la base est créé au démarrage.

### API sur la machine, base dans Docker

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet run --project src/Lab.Api
```

Le profil de lancement `http` écoute sur http://localhost:5080 et utilise la chaîne de connexion de `appsettings.Development.json`, qui correspond à la base Compose.

### Essayer les endpoints

[`src/Lab.Api/Lab.Api.http`](../../src/Lab.Api/Lab.Api.http) contient une requête pour chaque scénario d'exemple (201, 400, 404, 409, santé). Il fonctionne dans Visual Studio, Rider et VS Code (REST Client).

```bash
curl -i -X POST http://localhost:5080/items \
  -H "Content-Type: application/json" \
  -d '{ "title": "First item" }'
```

## Premières étapes sur une nouvelle solution

1. **Remplacer l'agrégat d'exemple.** `Item` et ses cas d'utilisation `CreateItem` / `GetItem` existent pour montrer chaque convention de bout en bout. Renommez-les ou remplacez-les par votre premier agrégat en suivant [Ajouter une feature](adding-a-feature.md). Supprimez les tests et requêtes correspondants.
2. **Passer aux migrations.** En Development, le schéma est créé avec `EnsureCreated` pour que l'exemple tourne sans configuration. Une fois votre modèle en place, ajoutez la première migration et retirez l'appel à `EnsureDatabaseCreatedAsync` de `Program.cs`. Voir [Persistance › Migrations](persistence.md#migrations).
3. **Revoir la configuration.** Les identifiants de `appsettings.Development.json` et `deploy/docker-compose.yml` ne servent qu'en local. Fournissez les vraies chaînes de connexion par variables d'environnement ou par un coffre de secrets. Voir [Configuration](configuration.md).
4. **Adapter le README** pour décrire votre service, et documenter les décisions de conception importantes sous forme d'ADR dans [`docs/adr`](../adr/README.md).
5. **Adapter les messages destinés aux utilisateurs** si besoin. Les messages de validation et d'erreur de l'exemple sont en français ; remplacez-les par la langue de votre produit.
