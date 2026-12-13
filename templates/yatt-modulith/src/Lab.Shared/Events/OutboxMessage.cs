namespace Lab.Shared.Events;

/// <summary>
/// Un événement en attente d'envoi, écrit dans la même transaction que le changement métier qui l'a produit.
/// Si la transaction échoue, l'événement n'existe pas ; si elle réussit, il sera livré, même après un redémarrage.
/// </summary>
public sealed class OutboxMessage
{
    public const int TypeMaxLength = 500;
    public const int ErrorMaxLength = 2000;

    public Guid Id { get; private set; }

    /// <summary>Nom complet du type .NET de l'événement, pour le désérialiser.</summary>
    public string Type { get; private set; } = string.Empty;

    /// <summary>L'événement sérialisé en JSON.</summary>
    public string Content { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Date de livraison réussie ; vide tant que l'événement est en attente.</summary>
    public DateTimeOffset? ProcessedAt { get; private set; }

    public int Attempts { get; private set; }

    /// <summary>Dernière erreur de livraison, pour le diagnostic.</summary>
    public string? Error { get; private set; }

    private OutboxMessage()
    {
    }

    internal static OutboxMessage Create(string type, string content, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        Type = type,
        Content = content,
        OccurredAt = now,
    };

    internal void MarkProcessed(DateTimeOffset now)
    {
        ProcessedAt = now;
        Error = null;
    }

    internal void MarkFailed(Exception exception)
    {
        Attempts++;
        var error = $"{exception.GetType().Name}: {exception.Message}";
        Error = error.Length <= ErrorMaxLength ? error : error[..ErrorMaxLength];
    }
}
