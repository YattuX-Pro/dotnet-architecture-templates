using System.ComponentModel.DataAnnotations;

namespace Lab.Shared.Events;

/// <summary>Réglages de la livraison des événements, lus dans la section <c>Outbox</c> et vérifiés au démarrage.</summary>
public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    /// <summary>Désactive la livraison (tests sans base, outil en ligne de commande...). Les événements restent dans l'outbox.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Intervalle entre deux lectures de l'outbox, en millisecondes.</summary>
    [Range(50, 60_000)]
    public int PollingIntervalMilliseconds { get; init; } = 1_000;

    /// <summary>Nombre maximal d'événements lus par passage.</summary>
    [Range(1, 1_000)]
    public int BatchSize { get; init; } = 20;

    /// <summary>Au-delà, l'événement n'est plus retenté : il reste dans l'outbox avec sa dernière erreur, à examiner.</summary>
    [Range(1, 100)]
    public int MaxAttempts { get; init; } = 5;
}
