using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Common.ExceptionHandlers;

/// <summary>
/// Dernier filet : toute exception qu'aucun autre gestionnaire n'a reconnue est une panne (500).
/// Le client ne reçoit qu'un message générique et le traceId ; le message et la pile d'appel
/// (qui peuvent contenir une chaîne de connexion, un nom de table...) ne vont que dans les logs.
/// </summary>
internal sealed partial class UnhandledExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<UnhandledExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        LogUnhandled(exception, httpContext.Request.Method, httpContext.Request.Path, traceId);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            // Exception n'est volontairement pas transmise : rien de l'exception ne doit partir vers le client.
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Erreur interne",
                Detail = "Une erreur inattendue est survenue. Communiquez le traceId au support pour retrouver le détail dans les logs.",
                Type = "https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.1",
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Erreur inattendue sur {Method} {Path} (traceId {TraceId})")]
    private partial void LogUnhandled(Exception exception, string method, string path, string traceId);
}
