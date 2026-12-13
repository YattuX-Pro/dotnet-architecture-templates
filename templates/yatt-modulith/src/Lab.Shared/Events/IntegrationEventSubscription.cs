namespace Lab.Shared.Events;

/// <summary>Un type d'événement auquel au moins un handler est abonné. Enregistré par AddModuleComponents.</summary>
public sealed record IntegrationEventSubscription(Type EventType);
