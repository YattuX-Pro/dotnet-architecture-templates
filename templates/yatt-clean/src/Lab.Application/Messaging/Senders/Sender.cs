using System.Collections.Concurrent;
using System.Reflection;
using Lab.Application.Messaging.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Application.Messaging.Senders;

/// <summary>
/// Médiateur maison, sans bibliothèque : il récupère dans le conteneur d'injection le handler
/// du message et les comportements (<see cref="IPipelineBehavior{TRequest, TResponse}"/>),
/// puis les emboîte comme des poupées russes :
/// <c>Behavior1 → Behavior2 → ... → Handler</c>.
/// Le premier comportement enregistré est le plus à l'extérieur.
/// </summary>
public sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    private static readonly MethodInfo SendCoreMethod =
        typeof(Sender).GetMethod(nameof(SendCoreAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    // SendAsync ne connaît que IRequest<TResponse>, pas le type exact du message (CreateItemCommand...).
    // On construit une fois par type la version générique de SendCoreAsync, puis on la garde en cache.
    private static readonly ConcurrentDictionary<(Type Request, Type Response), MethodInfo> Methods = new();

    public Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var method = Methods.GetOrAdd(
            (request.GetType(), typeof(TResponse)),
            key => SendCoreMethod.MakeGenericMethod(key.Request, key.Response));

        return (Task<TResponse>)method.Invoke(this, [request, cancellationToken])!;
    }

    private async Task<TResponse> SendCoreAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>
    {
        var handler = serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>();
        var behaviors = serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>().ToArray();

        // On part du handler (le centre) et on ajoute les comportements autour, du dernier au premier.
        Func<Task<TResponse>> next = () => handler.HandleAsync(request, cancellationToken);
        for (var i = behaviors.Length - 1; i >= 0; i--)
        {
            var behavior = behaviors[i];
            var inner = next;
            next = () => behavior.HandleAsync(request, inner, cancellationToken);
        }

        return await next();
    }
}
