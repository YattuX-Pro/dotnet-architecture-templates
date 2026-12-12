using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Common.ExceptionHandlers;

/// <summary>
/// Traduit une requête invalide (levée par ValidationBehavior) en 400 au format ValidationProblemDetails :
/// le client reçoit toutes les erreurs, rangées par champ, par exemple
/// <c>{ "errors": { "Title": ["Le titre est obligatoire."] } }</c>.
/// Les autres exceptions continuent vers le gestionnaire suivant.
/// </summary>
internal sealed class ValidationExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validationException)
        {
            return false;
        }

        var errors = validationException.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Requête invalide",
                Type = "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1",
            },
        });
    }
}
