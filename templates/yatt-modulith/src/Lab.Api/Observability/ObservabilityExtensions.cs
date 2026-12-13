using Lab.Shared.Events;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Lab.Api.Observability;

public static class ObservabilityExtensions
{
    /// <summary>
    /// Branche OpenTelemetry : traces (HTTP entrant et sortant, requêtes SQL), métriques (ASP.NET Core, HTTP, runtime .NET)
    /// et logs. L'export OTLP ne s'active que si <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> est défini : sans collecteur,
    /// l'application tourne exactement pareil, sans rien envoyer.
    /// </summary>
    public static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Les logs passent aussi par OpenTelemetry : ils portent le traceId de la requête et arrivent dans le même outil que les traces.
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var openTelemetry = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(
                serviceName: builder.Configuration["OTEL_SERVICE_NAME"] ?? builder.Environment.ApplicationName))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options =>
                    // Les sondes de santé sont appelées toutes les quelques secondes : les tracer noierait les vraies requêtes.
                    options.Filter = context => !context.Request.Path.StartsWithSegments(HealthEndpoints.BasePath, StringComparison.OrdinalIgnoreCase))
                .AddHttpClientInstrumentation()
                .AddNpgsql()
                // Une activité par événement livré entre modules (voir docs/integration-events.md).
                .AddSource(IntegrationEventDiagnostics.ActivitySourceName))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation());

        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            openTelemetry.UseOtlpExporter();
        }

        return builder;
    }
}
