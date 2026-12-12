using Lab.Api.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Common.ExceptionHandlers;

/// <summary>
/// Traduit une ressource introuvable (<see cref="NotFoundException"/>) en 404 au format ProblemDetails.
/// Les autres exceptions continuent vers le gestionnaire suivant.
/// </summary>
internal sealed class NotFoundExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not NotFoundException notFoundException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Ressource introuvable",
                Detail = notFoundException.Message,
                Type = "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.5",
            },
        });
    }
}
