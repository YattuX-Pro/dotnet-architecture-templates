namespace Lab.Shared.Events;

/// <summary>Identité de l'événement livré : son identifiant (stable d'une tentative à l'autre) et sa date.</summary>
public sealed record IntegrationEventContext(Guid MessageId, DateTimeOffset OccurredAt);
