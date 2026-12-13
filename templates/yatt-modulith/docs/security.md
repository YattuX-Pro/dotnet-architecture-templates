# Sécurité

**Français** | [English](en/security.md)

L'API applique trois protections par défaut : **authentification par jeton JWT**, **autorisation par permission** sur les écritures, et **limitation de débit**. CORS est fermé sauf pour les origines listées. Le code est le même dans tous les environnements : seule la configuration change.

## Authentification : jetons JWT (Bearer)

[`SecurityExtensions.AddSecurity`](../src/Lab.Api/Security/SecurityExtensions.cs) enregistre le schéma `Bearer` avec `AddJwtBearer()`. L'API ne crée pas de jetons : elle **vérifie** ceux émis par un fournisseur d'identité (Entra ID, Auth0, Keycloak, Cognito...). Pour chaque requête, elle contrôle la signature, l'émetteur (`iss`), l'audience (`aud`) et l'expiration.

Les paramètres viennent de la section `Authentication:Schemes:Bearer` :

| Clé | Exemple en production | Rôle |
| --- | --- | --- |
| `Authority` | `https://login.microsoftonline.com/<tenant>/v2.0` | Adresse du fournisseur. L'API y télécharge les clés publiques de signature (OpenID Connect discovery). |
| `ValidIssuer` | identique à `Authority` le plus souvent | Valeur attendue dans `iss` |
| `ValidAudiences` | `[ "api://contoso-orders" ]` | Valeurs acceptées dans `aud` : l'identifiant de cette API chez le fournisseur |

```bash
export Authentication__Schemes__Bearer__Authority="https://login.microsoftonline.com/<tenant>/v2.0"
export Authentication__Schemes__Bearer__ValidAudiences__0="api://contoso-orders"
```

`MapInboundClaims = false` garde les noms de claims du jeton (`sub`, `scope`) tels quels, au lieu de les traduire en URI Microsoft.

### En local : `dotnet user-jwts`

Le SDK .NET fournit un émetteur de jetons de développement. `appsettings.Development.json` contient déjà l'émetteur (`dotnet-user-jwts`) et l'audience (`http://localhost:5080`) qu'il utilise.

```bash
dotnet user-jwts create --project src/Lab.Api --scope catalog:write --scope orders:write
```

La commande affiche un jeton et range sa clé de signature dans les secrets utilisateur du projet (jamais dans le dépôt). Collez le jeton dans la variable `@token` de [`Lab.Api.http`](../src/Lab.Api/Lab.Api.http), ou :

```bash
curl -X POST http://localhost:5080/catalog/items \
  -H "Authorization: Bearer <jeton>" -H "Content-Type: application/json" \
  -d '{ "title": "Premier élément" }'
```

Avec Docker Compose, l'API du conteneur lit les mêmes secrets utilisateur, montés en lecture seule depuis `~/.microsoft/usersecrets` (sous Windows : définissez `USER_SECRETS_DIR=%APPDATA%\Microsoft\UserSecrets`). Ce montage et l'utilisateur `root` du conteneur ne servent qu'à la démo locale.

## Autorisation : une permission par action, déclarée par chaque module

Être authentifié ne suffit pas pour écrire : le jeton doit accorder la **permission** du module concerné (par un scope, un rôle... selon le fournisseur, voir [Changer de serveur d'authentification](#changer-de-serveur-dauthentification)). Chaque module déclare ses permissions lui-même, dans sa méthode `Add<Nom>Module()`, avec `AddPermissionPolicies` ([`PermissionPolicies`](../src/Lab.Shared/Security/PermissionPolicies.cs)). L'hôte ne les connaît pas : ajouter un module n'oblige pas à modifier `Program.cs` pour ses droits.

| Module | Politique (= permission exigée) | Constante | Utilisée par |
| --- | --- | --- | --- |
| Catalog | `catalog:write` | [`CatalogPermissions.Write`](../src/Modules/Catalog/Lab.Modules.Catalog/CatalogPermissions.cs) | `POST /catalog/items` |
| Orders | `orders:write` | [`OrdersPermissions.Write`](../src/Modules/Orders/Lab.Modules.Orders/OrdersPermissions.cs) | `POST /orders` |

```csharp
// Dans CatalogModule.AddCatalogModule
services.AddPermissionPolicies(CatalogPermissions.Write);

// Dans la slice
app.MapPost("/catalog/items", ...)
    .RequireAuthorization(CatalogPermissions.Write);
```

Un droit sur un module ne donne aucun droit sur un autre : un jeton `catalog:write` reçoit 403 sur `POST /orders`.

| Situation | Réponse |
| --- | --- |
| Pas de jeton, jeton expiré ou mal signé | 401 ProblemDetails |
| Jeton valide sans la permission | 403 ProblemDetails |
| Jeton valide avec la permission | La slice s'exécute |

Les lectures (`GET`) sont publiques dans l'exemple. Pour protéger toute l'API, ajoutez une `FallbackPolicy` dans `AddSecurity` ([`src/Lab.Api/Security`](../src/Lab.Api/Security/SecurityExtensions.cs)) :

```csharp
services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
```

**Garde-fou :** [`EndpointSecurityConventionTests`](../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) lit toutes les routes enregistrées et échoue si un endpoint `POST`, `PUT`, `PATCH` ou `DELETE` n'exige aucune autorisation. Oublier `RequireAuthorization` sur une nouvelle slice, dans n'importe quel module, fait échouer la CI.

## Changer de serveur d'authentification

Toute la sécurité est à un seul endroit : [`src/Lab.Api/Security`](../src/Lab.Api/Security). Les modules ne voient que le contrat de [`Lab.Shared/Security`](../src/Lab.Shared/Security) : `ICurrentUser`, `AddPermissionPolicies` et leurs noms de permissions. Ils ne lisent jamais un jeton, une claim ni `HttpContext.User` : [`SecurityConventionTests`](../tests/Lab.ArchitectureTests/Conventions/SecurityConventionTests.cs) fait échouer le build sinon.

Le code ne connaît aucun fournisseur en particulier. Keycloak, Microsoft Entra ID, Auth0, Okta ou n'importe quel serveur OpenID Connect se branchent par la **configuration** :

```
jeton ──► AddJwtBearer ──────────────► ClaimsMappingTransformation ──► claims de l'application ──► politiques, ICurrentUser,
          signature, iss, aud, exp     lit Authentication:Claims        app:user_id, app:permission    limitation de débit
          (Authentication:Schemes:Bearer)
```

| Fichier de `Security` | Rôle |
| --- | --- |
| `SecurityExtensions.cs` | Branche tout : JWT, traduction des claims, utilisateur courant, CORS |
| `ClaimsMappingOptions.cs` | Section `Authentication:Claims`, vérifiée au démarrage |
| `ClaimsMappingTransformation.cs` | Traduit les claims du fournisseur en claims `app:user_id` et `app:permission` |
| `HttpCurrentUser.cs` | Implémente `ICurrentUser` à partir de ces claims |

### La configuration

```json
"Authentication": {
  "Schemes": {
    "Bearer": { "Authority": "https://<serveur>", "ValidAudiences": [ "<identifiant de l'API>" ] }
  },
  "Claims": {
    "UserId": "sub",
    "Permissions": [ "scope", "scp" ]
  }
}
```

`Permissions` liste les claims qui accordent des permissions. Elles sont lues dans l'ordre et cumulées, sous toutes ces formes :

| Forme dans le jeton | Exemple | Configuration |
| --- | --- | --- |
| Liste séparée par des espaces | `"scope": "catalog:write profile"` | `"scope"` |
| Tableau JSON (ou plusieurs claims du même nom) | `"permissions": ["catalog:write"]` | `"permissions"` |
| Chemin dans une claim JSON | `"realm_access": { "roles": ["catalog:write"] }` | `"realm_access.roles"` |
| Nom de claim avec des points | `"https://contoso.com/roles": ["catalog:write"]` | `"https://contoso.com/roles"` |

Une claim `app:…` venue du jeton lui-même est ignorée : seules celles calculées par la traduction comptent.

### Exemples de fournisseurs

| Fournisseur | `Authority` | `UserId` | `Permissions` | À savoir |
| --- | --- | --- | --- | --- |
| Keycloak | `https://<hôte>/realms/<realm>` | `sub` | `["scope"]` (client scopes), `["realm_access.roles"]` (rôles de realm) ou `["resource_access.<client>.roles"]` (rôles de client) | Ajoutez un « audience mapper » au client : sans lui, l'audience du jeton vaut `account` |
| Microsoft Entra ID | `https://login.microsoftonline.com/<tenant>/v2.0` | `oid` | `["scp", "roles"]` | `scp` : permissions déléguées (un utilisateur) ; `roles` : rôles d'application (un service) |
| Auth0 | `https://<tenant>.auth0.com/` | `sub` | `["permissions"]` ou `["scope"]` | Activez RBAC et « Add Permissions in the Access Token » sur l'API |
| Okta | `https://<domaine>/oauth2/default` | `uid` | `["scp"]` | `sub` contient l'identifiant de connexion (souvent l'e-mail), `uid` l'identifiant stable |

Ces valeurs sont des points de départ : vérifiez-les dans la documentation de votre fournisseur et en décodant un jeton de test. Par variables d'environnement, avec Keycloak par exemple :

```bash
export Authentication__Schemes__Bearer__Authority="https://auth.contoso.com/realms/contoso"
export Authentication__Schemes__Bearer__ValidAudiences__0="lab-api"
export Authentication__Claims__Permissions__0="realm_access.roles"
export Authentication__Claims__Permissions__1="scope"
```

Une variable remplace un élément de tableau par son index : redéfinissez tous les éléments, sinon ceux de `appsettings.json` restent.

Tant que ces réglages suffisent, aucun fichier de code ne change. Pour un fournisseur aux jetons vraiment particuliers (droits obtenus par un appel d'API, claims chiffrées...), seul `ClaimsMappingTransformation.cs` est à adapter.

### Connaître l'utilisateur dans un module

Injectez `ICurrentUser`, jamais `HttpContext` :

```csharp
internal sealed class ListMyOrdersHandler(OrdersDbContext db, ICurrentUser currentUser) : ...
{
    // currentUser.Id : identifiant stable, quel que soit le fournisseur
    // currentUser.HasPermission("orders:read")
}
```

## Limitation de débit

[`RateLimitingExtensions`](../src/Lab.Api/RateLimiting/RateLimitingExtensions.cs) applique une fenêtre fixe par client : l'utilisateur authentifié (`ICurrentUser.Id`), sinon l'adresse IP. Au-delà de la limite, l'API répond **429** au format ProblemDetails avec l'en-tête `Retry-After`.

| Clé | Défaut | Rôle |
| --- | --- | --- |
| `RateLimiting:PermitLimit` | `100` | Requêtes autorisées par client et par fenêtre |
| `RateLimiting:WindowSeconds` | `60` | Durée de la fenêtre |

Les valeurs sont validées au démarrage (`ValidateOnStart`) : une valeur hors bornes arrête l'application immédiatement. Les sondes `/health/*` ne sont jamais limitées.

**Derrière un reverse proxy** (load balancer, ingress), l'adresse IP vue par l'API est celle du proxy : tous les clients anonymes partageraient le même quota. Activez les en-têtes transmis dans `Program.cs`, avant `UseRateLimiter()` :

```csharp
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Add(new IPNetwork(IPAddress.Parse("10.0.0.0"), 8)); // le réseau de vos proxys
});
// ...
app.UseForwardedHeaders();
```

## CORS

Un navigateur n'autorise une page web à appeler l'API depuis un autre domaine que si l'API le permet. `Cors:AllowedOrigins` liste ces origines :

```json
"Cors": { "AllowedOrigins": [ "https://app.contoso.com" ] }
```

Liste vide (défaut hors Development) : aucune origine autorisée, ce qui convient à une API appelée de serveur à serveur. `UseCors()` est placé avant `UseAuthentication()` : la requête preflight (`OPTIONS`) envoyée par le navigateur ne porte pas de jeton.

## Ordre des middlewares

```
UseExceptionHandler → UseStatusCodePages → UseCors → UseAuthentication → UseAuthorization → UseRateLimiter → endpoints
```

Le limiteur vient après l'authentification pour pouvoir compter par utilisateur. `UseStatusCodePages` donne un corps ProblemDetails aux 401 et 403, qui n'en ont pas par défaut.

## Ce que le template ne fait pas

- **HTTPS** : en conteneur, TLS est en général terminé par l'ingress ou le load balancer. Si l'API est exposée directement, ajoutez `UseHttpsRedirection()` et `UseHsts()`.
- **Secrets** : les identifiants versionnés (`lab`/`lab`) ne servent qu'en local. En production, lisez-les depuis des variables d'environnement ou le coffre de secrets de la plateforme.
