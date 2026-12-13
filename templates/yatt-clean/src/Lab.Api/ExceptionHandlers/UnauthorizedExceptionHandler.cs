using Lab.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.ExceptionHandlers;

/// <summary>
/// Traduit des identifiants refusés (<see cref="UnauthorizedException"/>) en 401 au format ProblemDetails.
/// Les autres exceptions continuent vers le gestionnaire suivant. Un appel sans jeton valide n'arrive pas
/// jusqu'ici : le middleware d'authentification répond 401 lui-même, et UseStatusCodePages ajoute le ProblemDetails.
/// </summary>
internal sealed class UnauthorizedExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not UnauthorizedException unauthorizedException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Non authentifié",
                Detail = unauthorizedException.Message,
                Type = "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.2",
            },
        });
    }
}
