using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Lab.Api.Common.Observability;

public static class HealthEndpoints
{
    public const string BasePath = "/health";

    /// <summary>Étiquette des vérifications qui conditionnent la sonde <c>/health/ready</c> (base de données, etc.).</summary>
    public const string ReadyTag = "ready";

    /// <summary>
    /// Deux sondes, comme les attend un orchestrateur (Kubernetes, Azure Container Apps...) :
    /// <list type="bullet">
    /// <item><c>/health/live</c> : le processus répond. N'appelle aucune dépendance : une base en panne ne doit pas faire redémarrer l'API.</item>
    /// <item><c>/health/ready</c> : l'API peut servir du trafic. Vérifie les dépendances marquées <see cref="ReadyTag"/>.</item>
    /// </list>
    /// Elles échappent à l'authentification et à la limitation de débit : l'orchestrateur doit toujours pouvoir les joindre.
    /// </summary>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        var health = app.MapGroup(BasePath)
            .AllowAnonymous()
            .DisableRateLimiting()
            .ExcludeFromDescription();

        health.MapHealthChecks("/live", new HealthCheckOptions { Predicate = _ => false });
        health.MapHealthChecks("/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) });

        return app;
    }
}
