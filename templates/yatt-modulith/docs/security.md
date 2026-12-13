# Sécurité

**Français** | [English](en/security.md)

L'API applique trois protections par défaut : **authentification par jeton JWT**, **autorisation par scope** sur les écritures, et **limitation de débit**. CORS est fermé sauf pour les origines listées. Le code est le même dans tous les environnements : seule la configuration change.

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

## Autorisation : un scope par permission, déclaré par chaque module

Être authentifié ne suffit pas pour écrire : le jeton doit porter le **scope** du module concerné. Chaque module déclare ses permissions lui-même, dans sa méthode `Add<Nom>Module()`, avec `AddScopePolicy` ([`ScopeAuthorization`](../src/Lab.Shared/Security/ScopeAuthorization.cs)). L'hôte ne les connaît pas : ajouter un module n'oblige pas à modifier `Program.cs` pour ses droits.

| Module | Politique (= scope exigé) | Constante | Utilisée par |
| --- | --- | --- | --- |
| Catalog | `catalog:write` | [`CatalogPermissions.Write`](../src/Modules/Catalog/Lab.Modules.Catalog/CatalogPermissions.cs) | `POST /catalog/items` |
| Orders | `orders:write` | [`OrdersPermissions.Write`](../src/Modules/Orders/Lab.Modules.Orders/OrdersPermissions.cs) | `POST /orders` |

```csharp
// Dans CatalogModule.AddCatalogModule
services.AddAuthorizationBuilder().AddScopePolicy(CatalogPermissions.Write);

// Dans la slice
app.MapPost("/catalog/items", ...)
    .RequireAuthorization(CatalogPermissions.Write);
```

Un droit sur un module ne donne aucun droit sur un autre : un jeton `catalog:write` reçoit 403 sur `POST /orders`.

| Situation | Réponse |
| --- | --- |
| Pas de jeton, jeton expiré ou mal signé | 401 ProblemDetails |
| Jeton valide sans le scope | 403 ProblemDetails |
| Jeton valide avec le scope | La slice s'exécute |

Les lectures (`GET`) sont publiques dans l'exemple. Pour protéger toute l'API, ajoutez une `FallbackPolicy` dans `AddSecurity` ([`src/Lab.Api/Security`](../src/Lab.Api/Security/SecurityExtensions.cs)) :

```csharp
services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
```

**Garde-fou :** [`EndpointSecurityConventionTests`](../tests/Lab.IntegrationTests/Security/EndpointSecurityConventionTests.cs) lit toutes les routes enregistrées et échoue si un endpoint `POST`, `PUT`, `PATCH` ou `DELETE` n'exige aucune autorisation. Oublier `RequireAuthorization` sur une nouvelle slice, dans n'importe quel module, fait échouer la CI.

## Limitation de débit

[`RateLimitingExtensions`](../src/Lab.Api/RateLimiting/RateLimitingExtensions.cs) applique une fenêtre fixe par client : l'utilisateur authentifié (`sub`), sinon l'adresse IP. Au-delà de la limite, l'API répond **429** au format ProblemDetails avec l'en-tête `Retry-After`.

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
