namespace Lab.Shared.Events;

/// <summary>
/// Réagit à un événement publié par un module (souvent un autre). Appelé par l'outbox, après la validation
/// de la transaction qui a publié l'événement, donc de façon asynchrone par rapport à la requête HTTP d'origine.
/// <para>
/// Livraison « au moins une fois » : un même événement peut arriver deux fois (nouvelle tentative après une panne).
/// Dérivez de <see cref="IdempotentIntegrationEventHandler{TEvent, TContext}"/> pour qu'un doublon soit ignoré.
/// </para>
/// </summary>
public interface IIntegrationEventHandler<in TEvent>
{
    Task HandleAsync(TEvent integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken);
}

/// <summary>Identité de l'événement livré : son identifiant (stable d'une tentative à l'autre) et sa date.</summary>
public sealed record IntegrationEventContext(Guid MessageId, DateTimeOffset OccurredAt);
