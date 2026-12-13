using System.ComponentModel.DataAnnotations;

namespace Lab.Api.Common.RateLimiting;

/// <summary>
/// Réglages de la limitation de débit, lus dans la section <c>RateLimiting</c>.
/// Vérifiés au démarrage : une valeur absurde arrête l'application tout de suite au lieu de la laisser tourner sans protection.
/// </summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Nombre de requêtes autorisées par client et par fenêtre.</summary>
    [Range(1, 100_000)]
    public int PermitLimit { get; init; } = 100;

    /// <summary>Durée de la fenêtre, en secondes.</summary>
    [Range(1, 3_600)]
    public int WindowSeconds { get; init; } = 60;
}
