namespace Lab.Modules.Orders.Contracts;

/// <summary>
/// Publié par le module Orders quand une commande est enregistrée. Les autres modules s'y abonnent
/// sans que Orders les connaisse. C'est un contrat : ajoutez des champs, n'en retirez ni n'en renommez aucun,
/// car des événements déjà écrits dans l'outbox doivent rester lisibles.
/// </summary>
public sealed record OrderPlacedIntegrationEvent(Guid OrderId, Guid ItemId, int Quantity, DateTimeOffset PlacedAt);
