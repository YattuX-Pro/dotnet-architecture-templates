namespace Lab.Application.Messaging.Interfaces;

/// <summary>
/// Étape du pipeline qui entoure chaque handler : elle peut agir avant et après,
/// sans que le handler le sache (journalisation, validation, transaction...).
/// Elle appelle <paramref name="next"/> pour passer à l'étape suivante, puis au handler.
/// </summary>
/// <remarks>
/// Ajouter un comportement = créer une classe qui implémente cette interface, puis l'enregistrer
/// dans AddApplication(). Aucun handler existant n'est modifié.
/// </remarks>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, Func<Task<TResponse>> next, CancellationToken cancellationToken);
}
