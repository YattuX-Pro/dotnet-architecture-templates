using System.Text.Json;

namespace Lab.Shared.Events;

internal static class IntegrationEventSerialization
{
    public static readonly JsonSerializerOptions Options = JsonSerializerOptions.Web;
}
