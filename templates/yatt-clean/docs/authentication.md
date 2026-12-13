# Authentification

**Français** | [English](en/authentication.md)

L'API authentifie ses appelants avec des **jetons JWT** émis par elle-même. Les comptes (adresse, empreinte du mot de passe, verrouillage) sont gérés par **ASP.NET Core Identity**, dans un projet dédié : `Lab.Identity`.

## Qui fait quoi

| Projet | Rôle | Ce qu'il ne connaît pas |
| --- | --- | --- |
| `Lab.Application` | Déclare les ports `IIdentityService`, `ITokenService`, `ICurrentUser` et les cas d'utilisation `Register`, `Login`, `GetCurrentUser` | ASP.NET Core Identity, les JWT, HTTP |
| `Lab.Identity` | Implémente `IIdentityService` (UserManager d'Identity) et `ITokenService` (JWT signé HMAC-SHA256) ; possède `AppIdentityDbContext` et ses migrations | L'Api, l'Infrastructure, le Domain |
| `Lab.Api` | Valide les jetons entrants (`AddJwtBearer`), expose `/auth/*`, implémente `ICurrentUser` à partir du `HttpContext` | Comment un jeton est fabriqué |

```mermaid
flowchart LR
    Api["Lab.Api<br/>AddJwtBearer, /auth/*, CurrentUser"] --> Identity
    Api --> Infrastructure
    Api --> Application
    Identity["Lab.Identity<br/>UserManager, AppIdentityDbContext,<br/>JwtTokenService"] --> Application
    Infrastructure["Lab.Infrastructure"] --> Application
    Application["Lab.Application<br/>IIdentityService, ITokenService, ICurrentUser"] --> Domain["Lab.Domain"]
```

`Lab.Identity` et `Lab.Infrastructure` sont deux adaptateurs voisins : aucun ne référence l'autre, et `LayerDependencyTests` le vérifie. Remplacer Identity par un fournisseur externe (Keycloak, Entra ID…) ne toucherait ni l'Application ni l'Infrastructure.

## Endpoints

| Méthode et route | Accès | Corps | Réponses |
| --- | --- | --- | --- |
| `POST /auth/register` | Anonyme | `{ "email", "password" }` | 201 `{ id, email }` · 400 (champ invalide ou mot de passe trop faible) · 409 (adresse déjà utilisée) |
| `POST /auth/login` | Anonyme | `{ "email", "password" }` | 200 `{ accessToken, tokenType: "Bearer", expiresAt }` · 401 |
| `GET /auth/me` | Jeton requis | — | 200 `{ id, email, roles }` · 401 |
| `POST /items` | Jeton requis | `{ "title" }` | 201 · 400 · 401 · 409 |
| `GET /items/{id}` | Anonyme | — | 200 · 404 |

Le client renvoie le jeton dans chaque requête protégée :

```http
GET /auth/me
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

Toutes les erreurs, 401 compris, sortent au format `ProblemDetails` : un 401 levé par le middleware (jeton absent ou invalide) reçoit son corps de `UseStatusCodePages`, un 401 levé par un handler (`UnauthorizedException`) passe par `UnauthorizedExceptionHandler`.

## Parcours d'une connexion

```mermaid
sequenceDiagram
    participant C as Client
    participant E as AuthEndpoints
    participant H as LoginCommandHandler
    participant I as IdentityService
    participant T as JwtTokenService
    C->>E: POST /auth/login { email, password }
    E->>H: sender.SendAsync(LoginCommand)
    H->>I: CheckCredentialsAsync(email, password)
    I-->>H: AuthenticatedUser, ou null (faux / verrouillé)
    alt null
        H-->>C: UnauthorizedException → 401
    else utilisateur
        H->>T: CreateAccessToken(user)
        T-->>H: AccessToken (JWT, expiresAt)
        H-->>C: 200 { accessToken, tokenType, expiresAt }
    end
```

Puis, à chaque requête protégée, `UseAuthentication` lit l'en-tête `Authorization`, vérifie le jeton et remplit `HttpContext.User`. `UseAuthorization` refuse l'accès (401) aux routes marquées `RequireAuthorization()` si l'utilisateur n'est pas authentifié. Un handler qui a besoin de savoir qui l'appelle injecte `ICurrentUser`.

## Le jeton

| Claim | Contenu |
| --- | --- |
| `sub` | Identifiant de l'utilisateur (lu par `CurrentUser.UserId`) |
| `email` | Adresse (sert de `User.Identity.Name`) |
| `role` | Un par rôle de l'utilisateur, absent s'il n'en a aucun |
| `jti` | Identifiant unique du jeton |
| `iss`, `aud` | Émetteur et destinataire, comparés à `Jwt:Issuer` et `Jwt:Audience` |
| `iat`, `nbf`, `exp` | Dates d'émission, de début et de fin de validité |

Un JWT est **signé, pas chiffré** : n'importe qui peut lire son contenu (essayez sur jwt.io). N'y mettez jamais de secret.

L'API refuse un jeton si une seule de ces vérifications échoue ([`ConfigureJwtBearerOptions`](../src/Lab.Api/Security/ConfigureJwtBearerOptions.cs)) : signature, algorithme (`HS256` uniquement), émetteur, destinataire, expiration (avec 30 secondes de tolérance d'horloge).

## Configuration

| Clé | Défaut | Description |
| --- | --- | --- |
| `Jwt:Issuer` | `lab-api` (`appsettings.json`) | Émetteur des jetons |
| `Jwt:Audience` | `lab-api` (`appsettings.json`) | Destinataire des jetons |
| `Jwt:AccessTokenLifetime` | `00:15:00` | Durée de vie d'un jeton |
| `Jwt:SigningKey` | **aucun** | Clé secrète HMAC, au moins 32 octets |

`Jwt:SigningKey` n'est écrite dans aucun fichier `appsettings*.json`. Le démarrage échoue avec un message explicite si elle manque ou est trop courte (`JwtOptionsValidator`, `ValidateOnStart`).

```bash
# En local (une fois par machine) : coffre de secrets de dotnet, hors du dépôt
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/Lab.Api

# Ailleurs : variable d'environnement ou coffre de secrets de la plateforme
export Jwt__SigningKey="..."
```

`deploy/docker-compose.yml` fournit une clé de démonstration pour que `docker compose up` fonctionne sans réglage ; elle ne doit servir nulle part ailleurs.

Qui connaît la clé peut fabriquer un jeton pour n'importe quel utilisateur. La changer invalide tous les jetons en cours.

## Règles des comptes

Réglées dans [`Lab.Identity/DependencyInjection.cs`](../src/Lab.Identity/DependencyInjection.cs) :

| Règle | Valeur |
| --- | --- |
| Mot de passe | 8 caractères minimum, au moins un chiffre, une minuscule et une majuscule |
| Adresse | Unique, insensible à la casse ; sert aussi de nom d'utilisateur |
| Verrouillage | 15 minutes après 5 mots de passe faux de suite |

Les messages d'Identity renvoyés au client sont traduits par `FrenchIdentityErrorDescriber`. La connexion répond toujours le même 401, avec le même message, que l'adresse soit inconnue, le mot de passe faux ou le compte verrouillé : on n'aide pas un attaquant à deviner les comptes.

## Base de données

`AppIdentityDbContext` utilise la même base que `AppDbContext`, mais dans le schéma PostgreSQL `identity`, avec sa propre table `identity.__EFMigrationsHistory`. Les deux contextes ont chacun leurs migrations :

| Contexte | Projet | Dossier des migrations |
| --- | --- | --- |
| `AppDbContext` | `Lab.Infrastructure` | `Persistence/Migrations` |
| `AppIdentityDbContext` | `Lab.Identity` | `Persistence/Migrations` |

```bash
dotnet ef migrations add AddDisplayName \
  --project src/Lab.Identity --startup-project src/Lab.Api \
  --context AppIdentityDbContext --output-dir Persistence/Migrations
```

En Development, `Program.cs` applique les migrations des deux contextes au démarrage. Voir [Persistance › Migrations](persistence.md#migrations) pour la production.

## Protéger un endpoint

```csharp
group.MapDelete("/{id:guid}", ...).RequireAuthorization();
```

Pour savoir qui appelle dans un handler, injectez `ICurrentUser` :

```csharp
public sealed class ArchiveItemCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser) ...
    var userId = currentUser.UserId ?? throw new UnauthorizedException("Authentification requise.");
```

Pour réserver une route à un rôle : `.RequireAuthorization(policy => policy.RequireRole("admin"))`. Les rôles se créent avec `RoleManager<IdentityRole<Guid>>` et s'attribuent avec `UserManager.AddToRoleAsync` (aucun endpoint d'administration n'est fourni).

## Tests

| Suite | Ce qui est vérifié |
| --- | --- |
| Unitaires | Handlers `Register`, `Login`, `GetCurrentUser` avec des faux (`FakeIdentityService`, `FakeTokenService`, `FakeCurrentUser`) ; le mot de passe n'apparaît jamais dans `ToString()` |
| Architecture | Application ne référence ni `Lab.Identity` ni ASP.NET Core Identity ; Identity ne référence ni l'Infrastructure, ni l'Api, ni le Domain ; conventions de dossiers d'Identity |
| Intégration | Parcours complet contre PostgreSQL : inscription, doublon, mot de passe faible, connexion, contenu du jeton, verrouillage, `/auth/me`, jetons falsifiés (autre clé, expiré, autre émetteur, autre audience), migrations des deux contextes |

`ApiFactory.CreateAuthenticatedClientAsync` crée un compte et se connecte par les vrais endpoints : les tests d'intégration n'ont aucun raccourci d'authentification.

## Pour aller plus loin

- **Refresh tokens** : un jeton long, stocké côté serveur et révocable, pour obtenir un nouveau jeton d'accès sans redemander le mot de passe.
- **Confirmation d'adresse et mot de passe oublié** : `AddDefaultTokenProviders()` et un service d'envoi d'e-mails.
- **Limitation de débit** sur `/auth/login`, en plus du verrouillage par compte.
- **Fournisseur d'identité externe** (Keycloak, Entra ID, Auth0) : supprimez `Lab.Identity`, configurez `AddJwtBearer` avec l'`Authority` du fournisseur, et gardez `ICurrentUser`. Voir [ADR 0003](adr/0003-identity-in-a-dedicated-project.md).
