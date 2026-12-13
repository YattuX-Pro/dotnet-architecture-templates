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
dotnet new yatt-clean -o Contoso.Orders
```

La valeur de `-n` (ou de `-o` si `-n` est absent) remplace le préfixe `Lab.` dans le fichier de solution, les noms de projets, les noms de dossiers et les namespaces. Les caractères autres que les lettres, les chiffres, `_` et `.` sont remplacés par `_`.

| Commande | Rôle |
| --- | --- |
| `dotnet new update` | Met à jour les templates installés vers leur dernière version publiée |
| `dotnet new uninstall Yatt.Templates` | Désinstalle le package de templates |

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

Le conteneur de l'API tourne avec `ASPNETCORE_ENVIRONMENT=Development` : le document OpenAPI est exposé et les migrations sont appliquées au démarrage. Compose fournit aussi une clé de signature JWT de démonstration.

### API sur la machine, base dans Docker

```bash
docker compose -f deploy/docker-compose.yml up -d db
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/Lab.Api   # une fois
dotnet run --project src/Lab.Api
```

La clé de signature des JWT n'est écrite dans aucun fichier du dépôt : sans elle, l'API refuse de démarrer et le message indique la commande ci-dessus. Voir [Authentification](authentication.md#configuration).

Le profil de lancement `http` écoute sur http://localhost:5080 et utilise la chaîne de connexion de `appsettings.Development.json`, qui correspond à la base Compose.

### Essayer les endpoints

[`src/Lab.Api/Lab.Api.http`](../src/Lab.Api/Lab.Api.http) contient une requête pour chaque scénario d'exemple : inscription, connexion (le jeton est réutilisé par les requêtes suivantes), 201, 400, 401, 404, 409, santé. Il fonctionne dans Visual Studio, Rider et VS Code (REST Client).

```bash
curl -X POST http://localhost:5080/auth/register -H "Content-Type: application/json" \
  -d '{ "email": "ada@example.com", "password": "Motdepasse1" }'

TOKEN=$(curl -s -X POST http://localhost:5080/auth/login -H "Content-Type: application/json" \
  -d '{ "email": "ada@example.com", "password": "Motdepasse1" }' | jq -r .accessToken)

curl -i -X POST http://localhost:5080/items -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" -d '{ "title": "First item" }'
```

## Premières étapes sur une nouvelle solution

1. **Remplacer l'agrégat d'exemple.** `Item` et ses cas d'utilisation `CreateItem` / `GetItem` existent pour montrer chaque convention de bout en bout. Renommez-les ou remplacez-les par votre premier agrégat en suivant [Ajouter une feature](adding-a-feature.md). Supprimez les tests et requêtes correspondants.
2. **Refaire la migration initiale.** Après avoir remplacé `Item`, supprimez `Lab.Infrastructure/Persistence/Migrations` et recréez `InitialCreate` pour votre modèle. Voir [Persistance › Migrations](persistence.md#migrations).
3. **Revoir la configuration.** Les identifiants de `appsettings.Development.json` et `deploy/docker-compose.yml` ne servent qu'en local. Fournissez les vraies chaînes de connexion et la clé `Jwt:SigningKey` par variables d'environnement ou par un coffre de secrets, et adaptez `Jwt:Issuer` / `Jwt:Audience`. Voir [Configuration](configuration.md).
4. **Adapter le README** pour décrire votre service, et documenter les décisions de conception importantes sous forme d'ADR dans [`docs/adr`](adr/README.md).
5. **Adapter les messages destinés aux utilisateurs** si besoin. Les messages de validation et d'erreur de l'exemple sont en français ; remplacez-les par la langue de votre produit.
