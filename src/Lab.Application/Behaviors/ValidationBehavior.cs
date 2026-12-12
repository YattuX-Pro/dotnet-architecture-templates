using FluentValidation;
using Lab.Application.Messaging.Interfaces;

namespace Lab.Application.Behaviors;

/// <summary>
/// Vérifie chaque message avec ses validateurs FluentValidation avant d'appeler le handler.
/// Si une règle échoue, il lève une <see cref="ValidationException"/> qui contient toutes les erreurs,
/// et le handler n'est jamais appelé. L'API la transforme en réponse 400 avec le détail par champ.
/// </summary>
/// <remarks>
/// Un message sans validateur passe directement. Pour valider un nouveau message, créez une classe
/// <c>&lt;Cas&gt;CommandValidator : AbstractValidator&lt;&lt;Cas&gt;Command&gt;</c> dans son dossier de feature :
/// elle est trouvée automatiquement, sans toucher à ce comportement ni au handler.
/// </remarks>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> HandleAsync(TRequest request, Func<Task<TResponse>> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        var errors = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            errors.AddRange(result.Errors);
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        return await next();
    }
}
