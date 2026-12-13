using System.Globalization;
using System.Threading.RateLimiting;
using Lab.Api.Common.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Lab.Api.Common.RateLimiting;

public static class RateLimitingExtensions
{
    /// <summary>
    /// Limite le nombre de requêtes par client (l'utilisateur authentifié, sinon l'adresse IP) sur une fenêtre fixe.
    /// Au-delà : 429 Too Many Requests au format ProblemDetails, avec l'en-tête <c>Retry-After</c>.
    /// </summary>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var options = context.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
                return RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = options.PermitLimit,
                    Window = TimeSpan.FromSeconds(options.WindowSeconds),
                    QueueLimit = 0,
                });
            });
            limiter.OnRejected = WriteProblemDetailsAsync;
        });

        return services;
    }

    // Derrière un reverse proxy, RemoteIpAddress est celle du proxy : configurez ForwardedHeaders (voir docs/security.md).
    // L'utilisateur vient d'ICurrentUser : la limitation ne dépend pas de la forme des jetons.
    private static string PartitionKey(HttpContext context) =>
        context.RequestServices.GetRequiredService<ICurrentUser>().Id is { } userId
            ? $"user:{userId}"
            : $"ip:{context.Connection.RemoteIpAddress}";

    private static async ValueTask WriteProblemDetailsAsync(OnRejectedContext rejected, CancellationToken cancellationToken)
    {
        var httpContext = rejected.HttpContext;
        if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var problemDetails = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Trop de requêtes",
                Detail = "Le nombre de requêtes autorisées est dépassé. Réessayez plus tard.",
                Type = "https://datatracker.ietf.org/doc/html/rfc6585#section-4",
            },
        });
    }
}
