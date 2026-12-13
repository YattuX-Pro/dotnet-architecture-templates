using Lab.Api.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Common.ExceptionHandlers;

/// <summary>
/// Traduit une violation de règle métier en 400 au format ProblemDetails (RFC 9457).
/// Les autres exceptions continuent vers le gestionnaire par défaut (500).
/// </summary>
internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Règle métier non respectée",
                Detail = domainException.Message,
                Type = "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1",
            },
        });
    }
}
