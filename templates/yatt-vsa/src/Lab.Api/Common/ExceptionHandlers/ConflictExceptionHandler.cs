using Lab.Api.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Common.ExceptionHandlers;

/// <summary>
/// Traduit un conflit avec l'état des données (<see cref="ConflictException"/>) en 409 au format ProblemDetails.
/// Les autres exceptions continuent vers le gestionnaire suivant.
/// </summary>
internal sealed class ConflictExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ConflictException conflictException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflit",
                Detail = conflictException.Message,
                Type = "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.10",
            },
        });
    }
}
