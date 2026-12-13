# Mediator and pipeline

[Français](../mediator-and-pipeline.md) | **English**

The Application layer exposes its use cases through a small in-house mediator. Endpoints send messages; the mediator resolves the matching handler and wraps it in an ordered pipeline of behaviors. There is no dependency on MediatR or any other mediator library ([ADR-0001](../adr/0001-in-house-mediator.md)).

## Contracts

All contracts live in [`Lab.Application/Messaging/Interfaces`](../../src/Lab.Application/Messaging/Interfaces).

| Type | Role |
| --- | --- |
| `IRequest<TResponse>` | Marker for a message: a command (changes state) or a query (reads state). |
| `IRequestHandler<TRequest, TResponse>` | Executes one use case. Exactly one handler per message. |
| `IPipelineBehavior<TRequest, TResponse>` | Wraps every handler; can act before and after calling `next()`. |
| `ISender` | Single entry point used by the Api layer: `SendAsync(request, cancellationToken)`. |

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

Commands and queries share the same contracts. The distinction is expressed by the type name suffix (`Command`, `Query`) and the folder (`Commands/`, `Queries/`), both enforced by architecture tests.

## How the sender works

[`Sender`](../../src/Lab.Application/Messaging/Senders/Sender.cs) resolves from the current DI scope:

1. the single `IRequestHandler<TRequest, TResponse>` for the message's runtime type;
2. all registered `IPipelineBehavior<TRequest, TResponse>` instances, in registration order.

It then composes them so that the **first registered behavior is the outermost**:

```
LoggingBehavior → ValidationBehavior → Handler
```

`SendAsync` only knows `IRequest<TResponse>`, so the sender builds a closed generic method for each `(request type, response type)` pair once and caches it in a `ConcurrentDictionary`. Per-call cost after the first call is one dictionary lookup and one reflection invoke.

Endpoints must inject `ISender`, never a handler directly; otherwise the pipeline is bypassed. `MessagingConventionTests.Les_endpoints_n_appellent_pas_les_handlers_directement` enforces this.

## Registration

[`AddApplication()`](../../src/Lab.Application/DependencyInjection.cs) registers everything the layer needs:

| Registration | Lifetime | Mechanism |
| --- | --- | --- |
| `ISender` → `Sender` | Scoped | Explicit |
| Every `IRequestHandler<,>` implementation in the assembly | Scoped | Assembly scan |
| Every FluentValidation `IValidator<T>` in the assembly | Scoped | `AddValidatorsFromAssembly` |
| `LoggingBehavior<,>`, then `ValidationBehavior<,>` | Scoped, open generic | Explicit, ordered |

Adding a handler or validator requires no change to this file.

## Built-in behaviors

### LoggingBehavior

[`LoggingBehavior`](../../src/Lab.Application/Behaviors/LoggingBehavior.cs) logs the start and end of every message with its type name and elapsed time (measured with `TimeProvider`). Handlers do not log their own entry and exit.

On failure it logs and rethrows. The level depends on whether the failure is the client's or the system's:

| Exception | Level | Resulting status |
| --- | --- | --- |
| `ValidationException` | Warning, with all validation messages | 400 |
| `DomainException` | Warning | 400 |
| `NotFoundException`, `ConflictException`, `UnauthorizedException` | Warning | 404, 409, 401 |
| Any other exception | Error | 500 |

It is registered first so that requests rejected by validation are logged too.

### ValidationBehavior

[`ValidationBehavior`](../../src/Lab.Application/Behaviors/ValidationBehavior.cs) runs every `IValidator<TRequest>` registered for the message, collects all failures, and throws a single `ValidationException` if there are any. The handler is never called for an invalid message. A message with no validator passes straight through.

Validators check the **shape** of the input (required fields, lengths, formats) and return every error at once, grouped by field. Entities still enforce their own invariants, so the domain stays protected even without a validator. Checks that need data (uniqueness, existence) belong in the handler.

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

Reuse domain constants (`Item.TitleMaxLength`) so the validator and the entity cannot drift apart.

## Writing a behavior

1. Create a class in `Lab.Application/Behaviors/` that implements `IPipelineBehavior<TRequest, TResponse>` with the constraint `where TRequest : IRequest<TResponse>`.
2. Do work before and/or after `await next()`. Always propagate the `CancellationToken` and rethrow exceptions you do not translate.
3. Register it in `AddApplication()` at the right position. Registration order is execution order, outermost first.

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

To apply a behavior to a subset of messages, constrain it with a marker interface (for example `where TRequest : ICommand<TResponse>`) or check the request type inside `HandleAsync` and call `next()` directly when it does not apply.

The behavior must live in a `Behaviors` namespace; `FolderConventionTests.Les_comportements_du_pipeline_sont_dans_Behaviors` enforces this.

## Testing

- **Handlers** are tested in isolation, constructed directly with fakes; no sender or pipeline involved. See [Testing](testing.md#unit-tests).
- **Behaviors** are tested by calling `HandleAsync` with a stub `next` delegate ([`LoggingBehaviorTests`](../../tests/Lab.UnitTests/Application/Behaviors/LoggingBehaviorTests.cs), [`ValidationBehaviorTests`](../../tests/Lab.UnitTests/Application/Behaviors/ValidationBehaviorTests.cs)).
- **Composition order** is covered by [`SenderTests`](../../tests/Lab.UnitTests/Application/Messaging/SenderTests.cs), which builds a real container with `AddApplication()` and a recording behavior.
