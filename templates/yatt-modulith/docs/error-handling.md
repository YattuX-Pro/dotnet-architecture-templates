# Gestion des erreurs

**Français** | [English](en/error-handling.md)

Toutes les réponses d'erreur utilisent un format unique : `ProblemDetails` tel que défini par la [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457), servi en `application/problem+json`. Les échecs attendus sont exprimés par des exceptions typées levées par les entités, les validateurs ou les handlers, puis traduites en HTTP par des gestionnaires dédiés dans l'hôte (`Lab.Api/ExceptionHandlers`) ([ADR-0002](adr/0002-exceptions-mapped-to-problem-details.md)).

## Types d'exceptions

Les exceptions partagées se trouvent dans [`Lab.Shared/Exceptions`](../src/Lab.Shared/Exceptions). Les exceptions de validation viennent de FluentValidation.

| Exception | Levée par | Signification | Statut |
| --- | --- | --- | --- |
| `FluentValidation.ValidationException` | `ValidationBehavior` | Le message a une forme invalide ; contient toutes les erreurs | 400 (`ValidationProblemDetails`) |
| `DomainException` | Entités | Un invariant métier n'est pas respecté | 400 |
| `NotFoundException(resourceName, key)` | Handlers | La ressource demandée n'existe pas | 404 |
| `ConflictException` | Handlers | La demande entre en conflit avec l'état actuel (par exemple un titre en double, détecté par le handler ou par l'index unique) | 409 |
| Toute autre exception | N'importe où | Une panne inattendue | 500 |

Trois autres réponses d'erreur ne viennent pas d'une exception, mais du pipeline HTTP. Elles utilisent le même format ProblemDetails, avec `instance` et `traceId` :

| Statut | Produit par | Quand |
| --- | --- | --- |
| 401 | Authentification + `UseStatusCodePages` | Jeton absent, expiré ou invalide sur un endpoint protégé |
| 403 | Autorisation + `UseStatusCodePages` | Jeton valide sans la permission exigée (par exemple `orders:write` pour créer un article) |
| 429 | Limitation de débit (`OnRejected`) | Quota du client dépassé ; en-tête `Retry-After` |

Voir [Sécurité](security.md).

Règles :

- Levez l'exception là où le problème est détecté : invariants dans les entités, existence et unicité dans les handlers.
- Les endpoints ne testent jamais `null` et ne construisent jamais de réponse d'erreur ; ils ne décrivent que le cas qui réussit.
- Les messages des exceptions 400, 404 et 409 sont renvoyés au client dans `detail`. Rédigez-les pour les consommateurs de l'API et n'y mettez aucune donnée sensible.

## Gestionnaires d'exceptions

`Program.cs` enregistre un [`IExceptionHandler`](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling#iexceptionhandler) par type d'exception ([`Program.cs`](../src/Lab.Api/Program.cs)). ASP.NET Core les essaie **dans l'ordre d'enregistrement** ; le premier qui renvoie `true` écrit la réponse.

```mermaid
flowchart LR
    ex(["Exception"]) --> v{"ValidationException ?"}
    v -->|oui| r400v["400 ValidationProblemDetails"]
    v -->|non| d{"DomainException ?"}
    d -->|oui| r400d["400 ProblemDetails"]
    d -->|non| n{"NotFoundException ?"}
    n -->|oui| r404["404 ProblemDetails"]
    n -->|non| c{"ConflictException ?"}
    c -->|oui| r409["409 ProblemDetails"]
    c -->|non| r500["500 ProblemDetails<br/>message générique uniquement"]
```

| Gestionnaire | Traite |
| --- | --- |
| [`ValidationExceptionHandler`](../src/Lab.Api/ExceptionHandlers/ValidationExceptionHandler.cs) | `ValidationException`, regroupée dans `errors` par nom de propriété |
| [`DomainExceptionHandler`](../src/Lab.Api/ExceptionHandlers/DomainExceptionHandler.cs) | `DomainException` |
| [`NotFoundExceptionHandler`](../src/Lab.Api/ExceptionHandlers/NotFoundExceptionHandler.cs) | `NotFoundException` |
| [`ConflictExceptionHandler`](../src/Lab.Api/ExceptionHandlers/ConflictExceptionHandler.cs) | `ConflictException` |
| [`UnhandledExceptionHandler`](../src/Lab.Api/ExceptionHandlers/UnhandledExceptionHandler.cs) | Tout le reste ; doit rester en dernier |

`UnhandledExceptionHandler` journalise l'exception au niveau Error avec la méthode, le chemin et le trace id, et renvoie un message générique. Il ne transmet volontairement pas l'exception au service ProblemDetails : aucun message ni aucune pile d'appel ne peut atteindre le client, quel que soit l'environnement.

`UseStatusCodePages()` transforme aussi en `ProblemDetails` les réponses d'erreur vides produites par le framework (par exemple une route inconnue).

## Contrat de réponse

`AddProblemDetails` ajoute deux membres à chaque réponse d'erreur :

| Membre | Valeur | Rôle |
| --- | --- | --- |
| `instance` | `"<MÉTHODE> <chemin>"`, par exemple `"GET /catalog/items/0190…"` | Identifie la requête en échec |
| `traceId` | `Activity.Current.Id`, ou `HttpContext.TraceIdentifier` | Relie la réponse aux logs et traces du serveur |

Erreur de validation :

```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1",
  "title": "Requête invalide",
  "status": 400,
  "errors": {
    "Title": ["Le titre est obligatoire."]
  },
  "instance": "POST /catalog/items",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

Panne inattendue :

```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.1",
  "title": "Erreur interne",
  "status": 500,
  "detail": "Une erreur inattendue est survenue. Communiquez le traceId au support pour retrouver le détail dans les logs.",
  "instance": "POST /catalog/items",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

## Journalisation

Les exceptions levées dans un cas d'utilisation sont journalisées une fois par `LoggingBehavior` avant d'atteindre les gestionnaires d'exceptions : erreurs client (400, 404, 409) en Warning, pannes en Error. Les pannes levées hors du pipeline sont journalisées par `UnhandledExceptionHandler`. Voir [Architecture › Médiateur et pipeline](architecture.md#médiateur-et-pipeline).

## Ajouter un type d'erreur

Exemple : une `ForbiddenException` traduite en 403.

1. Créez `ForbiddenException` dans `Lab.Shared/Exceptions/`, pour que tous les modules puissent la lever.
2. Créez `ForbiddenExceptionHandler` dans `Lab.Api/ExceptionHandlers/` sur le modèle de `NotFoundExceptionHandler` : renvoyez `false` pour les autres exceptions, fixez le code de statut et écrivez un `ProblemDetails` via `IProblemDetailsService`.
3. Enregistrez-le dans `Program.cs` **avant** `UnhandledExceptionHandler`.
4. Choisissez son niveau de log dans `LoggingBehavior` ; une erreur client doit être en Warning, pas en Error.
5. Ajoutez un cas dans [`ErrorResponseTests`](../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs).

## Tests

[`ErrorResponseTests`](../tests/Lab.IntegrationTests/Errors/ErrorResponseTests.cs) utilise [`ErrorApiFactory`](../tests/Lab.IntegrationTests/Fixtures/ErrorApiFactory.cs), qui lance l'API dans l'environnement `Production` et remplace `ISender` par un sender qui lève l'exception choisie par chaque test. Il vérifie le code de statut, le type de contenu, `instance`, `traceId` et l'absence de détail technique sur les 500, sans Docker ni base de données.
