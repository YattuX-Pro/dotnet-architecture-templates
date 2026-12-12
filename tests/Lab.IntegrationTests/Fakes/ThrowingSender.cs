using Lab.Application.Messaging.Interfaces;

namespace Lab.IntegrationTests.Fakes;

/// <summary>
/// Faux expéditeur qui lève toujours l'exception qu'on lui donne : chaque endpoint
/// échoue alors exactement comme on le veut, sans base de données ni vrai cas d'utilisation.
/// </summary>
internal sealed class ThrowingSender(Exception exception) : ISender
{
    public Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken) =>
        throw exception;
}
