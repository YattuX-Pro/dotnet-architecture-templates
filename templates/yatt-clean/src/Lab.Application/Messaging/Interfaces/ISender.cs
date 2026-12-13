namespace Lab.Application.Messaging.Interfaces;

/// <summary>
/// Point d'entrée unique vers les cas d'utilisation : l'API envoie un message,
/// l'expéditeur trouve son handler et le fait passer par tous les comportements du pipeline.
/// </summary>
public interface ISender
{
    Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken);
}
