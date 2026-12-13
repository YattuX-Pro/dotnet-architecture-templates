# Médiateur et pipeline

**Français** | [English](en/mediator-and-pipeline.md)

La couche Application expose ses cas d'utilisation via un petit médiateur maison. Les endpoints envoient des messages ; le médiateur trouve le handler correspondant et l'entoure d'un pipeline ordonné de behaviors. Aucune dépendance à MediatR ni à une autre bibliothèque de médiation ([ADR-0001](adr/0001-in-house-mediator.md)).

## Contrats

Tous les contrats se trouvent dans [`Lab.Application/Messaging/Interfaces`](../src/Lab.Application/Messaging/Interfaces).

| Type | Rôle |
| --- | --- |
| `IRequest<TResponse>` | Marque un message : une commande (modifie l'état) ou une requête (lit l'état). |
| `IRequestHandler<TRequest, TResponse>` | Exécute un cas d'utilisation. Exactement un handler par message. |
| `IPipelineBehavior<TRequest, TResponse>` | Entoure chaque handler ; peut agir avant et après l'appel à `next()`. |
| `ISender` | Point d'entrée unique utilisé par la couche Api : `SendAsync(request, cancellationToken)`. |

```csharp
public sealed record CreateItemCommand(string Title) : IRequest<CreateItemResponse>;

public sealed class CreateItemCommandHandler(IUnitOfWork unitOfWork, TimeProvider clock)
    : IRequestHandler<CreateItemCommand, CreateItemResponse>
{
    public async Task<CreateItemResponse> HandleAsync(CreateItemCommand request, CancellationToken cancellationToken)
    {
        // ...
    }
}
```

Commandes et requêtes partagent les mêmes contrats. La distinction passe par le suffixe du nom (`Command`, `Query`) et le dossier (`Commands/`, `Queries/`), tous deux vérifiés par les tests d'architecture.

## Fonctionnement du sender

[`Sender`](../src/Lab.Application/Messaging/Senders/Sender.cs) récupère dans le scope d'injection courant :

1. l'unique `IRequestHandler<TRequest, TResponse>` du type réel du message ;
2. tous les `IPipelineBehavior<TRequest, TResponse>` enregistrés, dans l'ordre d'enregistrement.

Il les emboîte ensuite de sorte que **le premier behavior enregistré soit le plus à l'extérieur** :

```
LoggingBehavior → ValidationBehavior → Handler
```

`SendAsync` ne connaît que `IRequest<TResponse>` : le sender construit donc une fois, pour chaque couple (type de requête, type de réponse), la méthode générique fermée correspondante, et la garde en cache dans un `ConcurrentDictionary`. Après le premier appel, le coût se limite à une recherche dans le dictionnaire et un appel par réflexion.

Les endpoints doivent injecter `ISender`, jamais un handler directement ; sinon le pipeline est contourné. `MessagingConventionTests.Les_endpoints_n_appellent_pas_les_handlers_directement` le vérifie.

## Enregistrement

[`AddApplication()`](../src/Lab.Application/DependencyInjection.cs) enregistre tout ce dont la couche a besoin :

| Enregistrement | Durée de vie | Mécanisme |
| --- | --- | --- |
| `ISender` → `Sender` | Scoped | Explicite |
| Chaque implémentation de `IRequestHandler<,>` de l'assembly | Scoped | Scan de l'assembly |
| Chaque `IValidator<T>` FluentValidation de l'assembly | Scoped | `AddValidatorsFromAssembly` |
| `LoggingBehavior<,>`, puis `ValidationBehavior<,>` | Scoped, générique ouvert | Explicite, ordonné |

Ajouter un handler ou un validateur ne demande aucune modification de ce fichier.

## Behaviors fournis

### LoggingBehavior

[`LoggingBehavior`](../src/Lab.Application/Behaviors/LoggingBehavior.cs) journalise le début et la fin de chaque message avec le nom de son type et sa durée (mesurée avec `TimeProvider`). Les handlers ne journalisent ni leur entrée ni leur sortie.

En cas d'échec, il journalise puis relance l'exception. Le niveau dépend de l'origine de l'erreur, client ou système :

| Exception | Niveau | Statut obtenu |
| --- | --- | --- |
| `ValidationException` | Warning, avec tous les messages de validation | 400 |
| `DomainException` | Warning | 400 |
| `NotFoundException`, `ConflictException`, `UnauthorizedException` | Warning | 404, 409, 401 |
| Toute autre exception | Error | 500 |

Il est enregistré en premier pour que les requêtes refusées par la validation soient aussi journalisées.

### ValidationBehavior

[`ValidationBehavior`](../src/Lab.Application/Behaviors/ValidationBehavior.cs) exécute chaque `IValidator<TRequest>` enregistré pour le message, rassemble toutes les erreurs et lève une seule `ValidationException` s'il y en a. Le handler n'est jamais appelé pour un message invalide. Un message sans validateur passe directement.

Les validateurs vérifient la **forme** de l'entrée (champs obligatoires, longueurs, formats) et renvoient toutes les erreurs d'un coup, regroupées par champ. Les entités appliquent toujours leurs propres invariants : le domaine reste protégé même sans validateur. Les vérifications qui ont besoin des données (unicité, existence) se font dans le handler.

```csharp
public sealed class CreateItemCommandValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty()
            .MaximumLength(Item.TitleMaxLength);
    }
}
```

Réutilisez les constantes du domaine (`Item.TitleMaxLength`) pour que le validateur et l'entité ne divergent pas.

## Écrire un behavior

1. Créez une classe dans `Lab.Application/Behaviors/` qui implémente `IPipelineBehavior<TRequest, TResponse>` avec la contrainte `where TRequest : IRequest<TResponse>`.
2. Agissez avant et/ou après `await next()`. Propagez toujours le `CancellationToken` et relancez les exceptions que vous ne traduisez pas.
3. Enregistrez-la dans `AddApplication()` à la bonne position. L'ordre d'enregistrement est l'ordre d'exécution, du plus extérieur au plus intérieur.

```csharp
public sealed class TransactionBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> HandleAsync(TRequest request, Func<Task<TResponse>> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        TResponse response = default!;
        await unitOfWork.ExecuteInTransactionAsync(async _ => response = await next(), cancellationToken);
        return response;
    }
}
```

Pour n'appliquer un behavior qu'à une partie des messages, contraignez-le avec une interface marqueur (par exemple `where TRequest : ICommand<TResponse>`) ou testez le type de la requête dans `HandleAsync` et appelez directement `next()` quand il ne s'applique pas.

Le behavior doit vivre dans un namespace `Behaviors` ; `FolderConventionTests.Les_comportements_du_pipeline_sont_dans_Behaviors` le vérifie.

## Tests

- **Les handlers** sont testés isolément, construits directement avec des faux ; ni sender ni pipeline. Voir [Tests](testing.md#tests-unitaires).
- **Les behaviors** sont testés en appelant `HandleAsync` avec un délégué `next` factice ([`LoggingBehaviorTests`](../tests/Lab.UnitTests/Application/Behaviors/LoggingBehaviorTests.cs), [`ValidationBehaviorTests`](../tests/Lab.UnitTests/Application/Behaviors/ValidationBehaviorTests.cs)).
- **L'ordre d'emboîtement** est couvert par [`SenderTests`](../tests/Lab.UnitTests/Application/Messaging/SenderTests.cs), qui construit un vrai conteneur avec `AddApplication()` et un behavior qui enregistre l'ordre d'exécution.
