namespace Lab.Application.Messaging.Interfaces;

/// <summary>
/// Traite un message précis : c'est le cas d'utilisation. Un handler par message,
/// enregistré automatiquement par AddApplication().
/// </summary>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
