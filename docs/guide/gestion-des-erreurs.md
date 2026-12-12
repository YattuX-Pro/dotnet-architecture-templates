# La gestion des erreurs : erreurs typées et ProblemDetails

## Le problème

Avant cette étape, l'API savait répondre 400 (requête invalide, règle métier), mais le reste était bricolé :

```csharp
var item = await sender.SendAsync(new GetItemQuery(id), cancellationToken);
return item is null ? TypedResults.NotFound() : TypedResults.Ok(item);
```

- chaque endpoint devait penser au cas « introuvable », avec un `null` qui voyage du dépôt jusqu'à l'API ;
- la 404 partait **sans corps**, alors que la 400 renvoyait un ProblemDetails : deux formats pour le client ;
- une panne (base coupée, bug) donnait une 500 sans moyen simple de retrouver la ligne de log correspondante.

## L'idée

1. **Le cas d'utilisation dit ce qui ne va pas, avec une exception typée.** Il ne connaît pas HTTP : il lève `NotFoundException` ou `ConflictException`, comme il levait déjà `DomainException`.
2. **L'API traduit chaque type d'exception en code HTTP**, à un seul endroit : les gestionnaires du dossier `ExceptionHandlers`.
3. **Toutes les réponses d'erreur ont le même format** : ProblemDetails ([RFC 9457](https://www.rfc-editor.org/rfc/rfc9457)), avec un `traceId`.

| Exception | Qui la lève | Code HTTP | Gestionnaire |
| --- | --- | --- | --- |
| `ValidationException` (FluentValidation) | [ValidationBehavior](../../src/Lab.Application/Behaviors/ValidationBehavior.cs) | 400 + erreurs par champ | [ValidationExceptionHandler](../../src/Lab.Api/ExceptionHandlers/ValidationExceptionHandler.cs) |
| [DomainException](../../src/Lab.Domain/Exceptions/DomainException.cs) | l'entité (`Item.Rename`) | 400 | [DomainExceptionHandler](../../src/Lab.Api/ExceptionHandlers/DomainExceptionHandler.cs) |
| [NotFoundException](../../src/Lab.Domain/Exceptions/NotFoundException.cs) | [GetItemQueryHandler](../../src/Lab.Application/Features/Items/Queries/GetItem/GetItemQueryHandler.cs) | 404 | [NotFoundExceptionHandler](../../src/Lab.Api/ExceptionHandlers/NotFoundExceptionHandler.cs) |
| [ConflictException](../../src/Lab.Domain/Exceptions/ConflictException.cs) | [CreateItemCommandHandler](../../src/Lab.Application/Features/Items/Commands/CreateItem/CreateItemCommandHandler.cs) (titre déjà utilisé) | 409 | [ConflictExceptionHandler](../../src/Lab.Api/ExceptionHandlers/ConflictExceptionHandler.cs) |
| n'importe quelle autre | un bug, la base coupée... | 500, **sans détail** | [UnhandledExceptionHandler](../../src/Lab.Api/ExceptionHandlers/UnhandledExceptionHandler.cs) |

Grâce à ça, l'endpoint ne décrit plus que le cas qui marche :

```csharp
group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
{
    var item = await sender.SendAsync(new GetItemQuery(id), cancellationToken);
    return TypedResults.Ok(item);
});
```

## Comment l'API choisit le gestionnaire

Dans [Program.cs](../../src/Lab.Api/Program.cs), les gestionnaires sont enregistrés dans un ordre précis :

```csharp
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();   // 400 + erreurs par champ
builder.Services.AddExceptionHandler<DomainExceptionHandler>();       // 400 règle métier
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();     // 404
builder.Services.AddExceptionHandler<ConflictExceptionHandler>();     // 409
builder.Services.AddExceptionHandler<UnhandledExceptionHandler>();    // 500
```

Quand une exception remonte, `app.UseExceptionHandler()` les essaie **dans cet ordre**. Chacun regarde le type : « ce n'est pas pour moi » (`return false`) ou « je réponds » (il écrit la réponse et renvoie `true`). `UnhandledExceptionHandler`, en dernier, accepte tout : c'est le filet de sécurité.

C'est encore le O de SOLID : ajouter un nouveau type d'erreur, c'est une exception, un gestionnaire et une ligne ici. Aucun endpoint ne change.

## Un format unique, avec un traceId

Toutes les erreurs ressemblent à ceci (ici `GET /items/{id}` sur un élément qui n'existe pas) :

```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.5",
  "title": "Ressource introuvable",
  "status": 404,
  "detail": "Item « 0190a000-0000-7000-8000-000000000001 » est introuvable.",
  "instance": "GET /items/0190a000-0000-7000-8000-000000000001",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

Le `traceId` et l'`instance` sont ajoutés pour **toutes** les erreurs, à un seul endroit, dans `Program.cs` :

```csharp
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    var request = context.HttpContext.Request;
    context.ProblemDetails.Instance ??= $"{request.Method} {request.Path}";
    context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
});
```

Même une route qui n'existe pas (`GET /nimporte-quoi`) répond avec ce format, grâce à `app.UseStatusCodePages()`.

**À quoi sert le traceId ?** C'est l'identifiant de la requête. Un utilisateur qui voit une erreur le communique au support ; on cherche ce même identifiant dans les logs et on retrouve la ligne qui explique tout (l'exception, la pile d'appel). Avec OpenTelemetry, c'est aussi l'identifiant de la trace distribuée.

## La 500 : ne rien laisser fuiter

Une exception inattendue peut contenir des secrets : une chaîne de connexion, un nom de table, un chemin de fichier. [UnhandledExceptionHandler](../../src/Lab.Api/ExceptionHandlers/UnhandledExceptionHandler.cs) sépare donc les deux publics :

- **le client** reçoit un message générique : « Une erreur inattendue est survenue. Communiquez le traceId au support... » ;
- **les logs** reçoivent tout : l'exception complète, la méthode, le chemin et le traceId.

```
fail: Lab.Api.ExceptionHandlers.UnhandledExceptionHandler
      Erreur inattendue sur GET /items/0190... (traceId 00-4bf92f35...-00)
      System.InvalidOperationException: Connexion refusée...
```

Le test `Une_exception_inattendue_renvoie_500_sans_aucun_detail_technique` le vérifie avec une exception qui contient un faux mot de passe : il ne doit apparaître nulle part dans la réponse.

## Exceptions ou « Result pattern » ?

Une autre école fait renvoyer aux handlers un objet `Result` (succès ou erreur) au lieu de lever une exception. C'est plus explicite et un peu plus rapide, mais il faut le tester et le propager partout. Ici on garde les **exceptions** : c'est le mécanisme standard de .NET, le code des handlers reste court, et `IExceptionHandler` centralise la traduction. Les deux approches se défendent ; l'important est de n'en avoir qu'une dans un projet.

## Où ranger les exceptions ?

Les trois exceptions vivent dans `Lab.Domain/Exceptions` : la règle d'architecture `Chaque_type_est_dans_le_dossier_de_son_role` ([FolderConventionTests](../../tests/Lab.ArchitectureTests/Conventions/FolderConventionTests.cs)) impose qu'un type dont le nom finit par `Exception` soit dans un dossier `Exceptions`. L'Application et l'API dépendent du domaine, elles peuvent donc toutes les deux les utiliser. Le domaine, lui, ne sait toujours rien de HTTP : c'est l'API qui décide que « introuvable » veut dire 404.

## Ce que prouvent les tests

| Test | Ce qu'il prouve |
| --- | --- |
| [ErrorResponseTests](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) | un test par type d'erreur : le bon code HTTP, `application/problem+json`, `status`, `title`, `type`, `instance` et `traceId` ; la 500 ne contient ni le message, ni le type de l'exception, ni la pile d'appel. Ces tests remplacent `ISender` par un [ThrowingSender](../../tests/Lab.IntegrationTests/Fakes/ThrowingSender.cs) : pas de base, pas besoin de Docker |
| [ItemEndpointsTests](../../tests/Lab.IntegrationTests/Endpoints/ItemEndpointsTests.cs) | les vrais chemins avec PostgreSQL : élément inconnu → 404, titre déjà utilisé → 409 |
| [GetItemQueryHandlerTests](../../tests/Lab.UnitTests/Application/Features/Items/Queries/GetItem/GetItemQueryHandlerTests.cs), [CreateItemCommandHandlerTests](../../tests/Lab.UnitTests/Application/Features/Items/Commands/CreateItem/CreateItemCommandHandlerTests.cs) | le handler lève la bonne exception, et rien n'est enregistré en cas de conflit |
| [LoggingBehaviorTests](../../tests/Lab.UnitTests/Application/Behaviors/LoggingBehaviorTests.cs) | introuvable et conflit sont notés en avertissement (erreur du client), pas en erreur |

Pour lancer seulement les tests d'erreurs, sans Docker :

```bash
dotnet test --project tests/Lab.IntegrationTests -- --filter-class "*ErrorResponseTests"
```

## Exercice

Ajoutez une **403 Forbidden** :

1. Créez `ForbiddenException` dans `src/Lab.Domain/Exceptions/`.
2. Écrivez d'abord le test dans [ErrorResponseTests](../../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) : il échoue avec une 500, puisque personne ne connaît encore l'exception (c'est le filet de sécurité qui répond).
3. Créez `ForbiddenExceptionHandler` dans `src/Lab.Api/ExceptionHandlers/` en copiant `ConflictExceptionHandler`, et enregistrez-le dans `Program.cs`, **avant** `UnhandledExceptionHandler`.

Question bonus : deux requêtes qui créent le même titre au même instant passent toutes les deux la vérification `ExistsWithTitleAsync`. Comment l'empêcher ? (indice : un index unique dans [ItemConfiguration](../../src/Lab.Infrastructure/Persistence/Configurations/ItemConfiguration.cs), et traduire l'erreur de la base en `ConflictException`.)

## Pour aller plus loin

- [Gérer les erreurs dans ASP.NET Core (IExceptionHandler, ProblemDetails)](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling)
- [RFC 9457 : Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457)
- [Codes de statut HTTP (RFC 9110)](https://www.rfc-editor.org/rfc/rfc9110#section-15)
- [W3C Trace Context : le format du traceId](https://www.w3.org/TR/trace-context/)
