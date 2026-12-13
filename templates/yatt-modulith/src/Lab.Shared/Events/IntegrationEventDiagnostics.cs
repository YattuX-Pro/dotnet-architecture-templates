using System.Diagnostics;

namespace Lab.Shared.Events;

/// <summary>
/// Source des traces de livraison d'événements. Chaque message livré ouvre une activité « deliver &lt;Événement&gt; » :
/// les requêtes SQL de ses handlers apparaissent dessous, dans le même outil que les requêtes HTTP.
/// À déclarer dans la configuration OpenTelemetry avec <c>AddSource(IntegrationEventDiagnostics.ActivitySourceName)</c>.
/// </summary>
public static class IntegrationEventDiagnostics
{
    public const string ActivitySourceName = "Lab.Shared.Events";

    internal static readonly ActivitySource Source = new(ActivitySourceName);
}
