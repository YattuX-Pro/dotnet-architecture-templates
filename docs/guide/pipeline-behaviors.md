# Le pipeline et ses comportements (logging)

## Le problème

On veut savoir, pour chaque cas d'utilisation : lequel a été appelé, combien de temps il a pris, et s'il a échoué. La solution naïve écrit le log dans chaque cas d'utilisation :

```csharp
public async Task<ItemResponse> CreateAsync(CreateItemCommand command, CancellationToken ct)
{
    var start = Stopwatch.GetTimestamp();
    logger.LogInformation("Début de CreateItem");
    try
    {
        // ... le vrai travail, 4 lignes ...
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Échec de CreateItem");
        throw;
    }
    finally { /* durée... */ }
}
```

Quinze lignes de log pour quatre lignes de métier, recopiées dans **chaque** cas d'utilisation. Le jour où l'on veut aussi valider les entrées ou mesurer les performances, il faut repasser dans tous les fichiers.

## L'idée

On sépare le **message** (ce qu'on demande) de **celui qui le traite** (le handler), et on fait passer chaque message dans un **pipeline** : une suite d'étapes, les *comportements* (behaviors), qui entourent le handler comme des poupées russes.

```
ItemEndpoints ──SendAsync(command)──▶ Sender
                                        │
                     ┌──────────────────▼──────────────────┐
                     │ LoggingBehavior                     │  « Début de CreateItemCommand »
                     │   ┌─────────────────────────────┐   │
                     │   │ ValidationBehavior          │   │
                     │   │   ┌─────────────────────┐   │   │
                     │   │   │ CreateItemCommand-  │   │   │  le vrai travail
                     │   │   │ Handler             │   │   │
                     │   │   └─────────────────────┘   │   │
                     │   └─────────────────────────────┘   │
                     └──────────────────┬──────────────────┘  « Fin de CreateItemCommand en 3,2 ms »
                                        ▼
                                CreateItemResponse
```

Chaque comportement reçoit le message et une fonction `next` : il fait quelque chose **avant**, appelle `next()` (l'étape suivante, puis le handler), et fait quelque chose **après**. Le handler, lui, ne sait même pas que le pipeline existe.

| Qui | Rôle | Fichier |
| --- | --- | --- |
| Commande | message qui **modifie** l'état | [CreateItemCommand.cs](../../src/Lab.Application/Features/Items/Commands/CreateItem/CreateItemCommand.cs) |
| Requête | message qui **lit** sans rien modifier | [GetItemQuery.cs](../../src/Lab.Application/Features/Items/Queries/GetItem/GetItemQuery.cs) |
| Handler | le cas d'utilisation : **un** handler par message | [CreateItemCommandHandler.cs](../../src/Lab.Application/Features/Items/Commands/CreateItem/CreateItemCommandHandler.cs), [GetItemQueryHandler.cs](../../src/Lab.Application/Features/Items/Queries/GetItem/GetItemQueryHandler.cs) |
| Comportement | étape commune à tous les messages | [LoggingBehavior.cs](../../src/Lab.Application/Behaviors/LoggingBehavior.cs), [ValidationBehavior.cs](../../src/Lab.Application/Behaviors/ValidationBehavior.cs) |
| Expéditeur (`ISender`) | trouve le handler, construit le pipeline, l'exécute | [ISender.cs](../../src/Lab.Application/Messaging/Interfaces/ISender.cs), [Sender.cs](../../src/Lab.Application/Messaging/Senders/Sender.cs) |

Séparer commandes et requêtes s'appelle **CQRS** (*Command Query Responsibility Segregation*). Ici on l'applique dans sa version la plus simple : deux sortes de messages, la même base.

## Ce que journalise `LoggingBehavior`

| Situation | Niveau | Exemple de ligne |
| --- | --- | --- |
| Début | Information | `Début de CreateItemCommand` |
| Succès | Information | `Fin de CreateItemCommand en 3,2 ms` |
| Requête invalide (`ValidationException`) | Warning | `Requête CreateItemCommand invalide après 0,2 ms : Le titre est obligatoire.` |
| Règle métier non respectée (`DomainException`) | Warning | `Règle métier non respectée dans CreateItemCommand après 0,4 ms : Le titre est obligatoire.` |
| Introuvable ou conflit (`NotFoundException`, `ConflictException`) | Warning | `GetItemQuery refusé après 1,1 ms : Item « 0190... » est introuvable.` |
| Toute autre exception | Error | `Échec de CreateItemCommand après 5001 ms` (+ la pile d'appel) |

Une requête invalide, une règle métier non respectée, un élément introuvable ou un conflit sont des erreurs **du client** (l'API répond 400, 404 ou 409, voir [gestion-des-erreurs.md](gestion-des-erreurs.md)) : ce n'est pas une panne, d'où le simple avertissement. Dans tous les cas l'exception **continue son chemin** (`throw;`) : le comportement observe, il ne cache rien.

Les messages utilisent des *placeholders* (`{RequestName}`, `{ElapsedMilliseconds}`) et non une chaîne construite avec `$"..."` : c'est la **journalisation structurée**. Un outil comme Seq ou Grafana Loki peut alors filtrer « toutes les requêtes `CreateItemCommand` de plus de 500 ms ».

Pour voir les lignes : lancez l'API (`dotnet run --project src/Lab.Api`), envoyez une requête depuis [Lab.Api.http](../../src/Lab.Api/Lab.Api.http), et regardez la console.

## Le O de SOLID : ouvert à l'extension, fermé à la modification

Le principe **Open/Closed** dit qu'on doit pouvoir **ajouter** un comportement sans **modifier** le code qui marche déjà.

Avec le pipeline :

- ajouter le logging n'a demandé **aucune ligne** dans les handlers ;
- ajouter la validation a suivi le même chemin : **une nouvelle classe** (`ValidationBehavior`) qui implémente `IPipelineBehavior<,>` et **une ligne** dans [DependencyInjection.cs](../../src/Lab.Application/DependencyInjection.cs). Aucun handler n'a changé :

```csharp
services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>)); // ajouté sans toucher au reste
```

- une mesure de performance ou une transaction se brancheraient exactement de la même façon ;

- ajouter un nouveau cas d'utilisation, c'est créer une commande et son handler : `AddApplication()` trouve les handlers tout seul, et le nouveau handler profite immédiatement du logging.

L'ordre d'enregistrement est l'ordre du pipeline : le premier enregistré est la poupée la plus à l'extérieur. Mettre le logging en premier lui permet de mesurer tout le reste, validation comprise.

## La validation : `ValidationBehavior`

Deuxième poupée, juste après le logging. Avant d'appeler `next()`, elle passe le message à tous ses **validateurs** [FluentValidation](https://docs.fluentvalidation.net/) (bibliothèque gratuite, licence Apache 2.0). Si une règle échoue, elle lève une `ValidationException` avec **toutes** les erreurs, et le handler n'est **jamais** appelé.

Le validateur vit à côté de sa commande, dans le dossier du cas d'utilisation ([CreateItemCommandValidator.cs](../../src/Lab.Application/Features/Items/Commands/CreateItem/CreateItemCommandValidator.cs)) :

```csharp
public sealed class CreateItemCommandValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty().WithMessage("Le titre est obligatoire.")
            .MaximumLength(Item.TitleMaxLength);
    }
}
```

`AddValidatorsFromAssembly` le trouve tout seul. Un message sans validateur (comme `GetItemQuery`) passe directement.

Côté API, [ValidationExceptionHandler.cs](../../src/Lab.Api/ExceptionHandlers/ValidationExceptionHandler.cs) transforme l'exception en **400** avec le détail par champ :

```json
{ "title": "Requête invalide", "status": 400, "errors": { "Title": ["Le titre est obligatoire."] } }
```

**Validation ou règle métier ?** Le validateur vérifie la **forme** de la requête (champ vide, trop long, format d'e-mail) et renvoie toutes les erreurs d'un coup, pour aider le client. L'entité `Item` garde ses propres règles (`DomainException`) : c'est le dernier rempart, qui protège le domaine même si une requête arrive par un autre chemin.

Le chemin d'une requête invalide : `LoggingBehavior` (« Début ») → `ValidationBehavior` lève l'exception → `LoggingBehavior` l'attrape, écrit un avertissement et la relance → `ValidationExceptionHandler` répond 400.

## Pourquoi un médiateur « maison » et pas MediatR ?

[MediatR](https://github.com/jbogard/MediatR) est la bibliothèque la plus connue pour ce pattern, mais depuis la version 13 (2025) elle est sous double licence : payante pour les entreprises, gratuite seulement sous conditions. Il existe une alternative gratuite (MIT), [Mediator](https://github.com/martinothamar/Mediator), très rapide grâce à un générateur de code.

Ici, le médiateur tient en **un fichier** ([Sender.cs](../../src/Lab.Application/Messaging/Senders/Sender.cs), une cinquantaine de lignes) et **quatre petites interfaces**. Aucun paquet à ajouter, aucune licence à surveiller, et surtout rien de magique : on peut lire tout le chemin d'un message, de l'endpoint au handler. C'est le meilleur choix pour apprendre. Les interfaces ont la même forme que celles de MediatR et de Mediator : passer à l'une d'elles plus tard demanderait surtout de changer les `using`.

## Le chemin d'une requête POST /items

1. [ItemEndpoints.cs](../../src/Lab.Api/Endpoints/ItemEndpoints.cs) reçoit le JSON, le transforme en `CreateItemCommand` et appelle `sender.SendAsync(command)`. L'endpoint ne connaît que `ISender`, jamais un handler.
2. `Sender` demande au conteneur d'injection le handler `IRequestHandler<CreateItemCommand, CreateItemResponse>` et tous les `IPipelineBehavior<CreateItemCommand, CreateItemResponse>`.
3. Il les emboîte : `LoggingBehavior → CreateItemCommandHandler`, puis lance le tout.
4. `LoggingBehavior` écrit « Début », appelle `next()`, et écrit « Fin » avec la durée, ou l'erreur.

## Ce que prouvent les tests

| Test | Ce qu'il prouve |
| --- | --- |
| [LoggingBehaviorTests](../../tests/Lab.UnitTests/Application/Behaviors/LoggingBehaviorTests.cs) | début et fin journalisés avec le nom du message ; règle métier → Warning, autre exception → Error, et l'exception continue |
| [ValidationBehaviorTests](../../tests/Lab.UnitTests/Application/Behaviors/ValidationBehaviorTests.cs), [CreateItemCommandValidatorTests](../../tests/Lab.UnitTests/Application/Features/Items/Commands/CreateItem/CreateItemCommandValidatorTests.cs) | une requête invalide n'atteint jamais le handler, les erreurs de tous les validateurs sont réunies, et chaque règle du validateur |
| [SenderTests](../../tests/Lab.UnitTests/Application/Messaging/SenderTests.cs) | avec le vrai conteneur : le bon handler répond, le message passe par `LoggingBehavior`, et les comportements s'emboîtent dans l'ordre d'enregistrement |
| [CreateItemCommandHandlerTests](../../tests/Lab.UnitTests/Application/Features/Items/Commands/CreateItem/CreateItemCommandHandlerTests.cs), [GetItemQueryHandlerTests](../../tests/Lab.UnitTests/Application/Features/Items/Queries/GetItem/GetItemQueryHandlerTests.cs) | les handlers seuls, sans pipeline : on teste le métier sans s'occuper du logging |
| [MessagingConventionTests](../../tests/Lab.ArchitectureTests/Conventions/MessagingConventionTests.cs) | chaque commande ou requête a exactement un handler ; les endpoints passent par `ISender` |
| [FolderConventionTests](../../tests/Lab.ArchitectureTests/Conventions/FolderConventionTests.cs) | `...Command` dans `Features/<Feature>/Commands/<Cas>/`, `...Query` dans `Features/<Feature>/Queries/<Cas>/`, chaque handler à côté de son message, comportements dans `Behaviors/` |

## Exercice

Ajoutez un `PerformanceBehavior` qui écrit un **Warning** quand un message prend plus de 500 ms :

1. Créez `src/Lab.Application/Behaviors/PerformanceBehavior.cs`, qui implémente `IPipelineBehavior<TRequest, TResponse>` (inspirez-vous de `LoggingBehavior`).
2. Écrivez d'abord son test dans `tests/Lab.UnitTests/Application/Behaviors/`, avec un `next` qui attend : utilisez une fausse horloge (`TimeProvider`) pour ne pas ralentir le test.
3. Enregistrez-le dans `AddApplication()`, après `LoggingBehavior`.

Constatez qu'aucun handler, aucun endpoint et aucun test existant n'a changé : c'est le O de SOLID.

## Pour aller plus loin

- [Principe ouvert/fermé (SOLID)](https://en.wikipedia.org/wiki/Open%E2%80%93closed_principle)
- [CQRS, Martin Fowler](https://martinfowler.com/bliki/CQRS.html)
- [Journalisation dans .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging)
- [Journalisation structurée et modèles de messages](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging#log-message-template)
- [Mediator (martinothamar), alternative MIT à MediatR](https://github.com/martinothamar/Mediator)
