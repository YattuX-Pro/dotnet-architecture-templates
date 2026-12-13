namespace Lab.Shared.Events;

/// <summary>Un type d'événement auquel au moins un handler est abonné. Enregistré par AddModuleComponents.</summary>
public sealed record IntegrationEventSubscription(Type EventType);

/// <summary>
/// Retrouve le type .NET d'un événement à partir du nom stocké dans l'outbox.
/// Seuls les types qui ont un handler sont connus : un événement sans abonné est simplement marqué comme traité.
/// </summary>
public sealed class IntegrationEventTypeRegistry(IEnumerable<IntegrationEventSubscription> subscriptions)
{
    private readonly Dictionary<string, Type> _types = subscriptions
        .Select(subscription => subscription.EventType)
        .Distinct()
        .ToDictionary(type => type.FullName!, StringComparer.Ordinal);

    public Type? Find(string typeName) => _types.GetValueOrDefault(typeName);
}
