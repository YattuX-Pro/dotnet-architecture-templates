using Lab.Application.Messaging.Interfaces;

namespace Lab.UnitTests.Fakes;

/// <summary>
/// Faux comportement : note son passage avant et après le handler, pour vérifier l'ordre du pipeline.
/// </summary>
internal sealed class RecordingBehavior<TRequest, TResponse>(string name, List<string> journal)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> HandleAsync(TRequest request, Func<Task<TResponse>> next, CancellationToken cancellationToken)
    {
        journal.Add($"{name} avant");
        var response = await next();
        journal.Add($"{name} après");
        return response;
    }
}
