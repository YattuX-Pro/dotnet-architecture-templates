namespace Lab.Shared.Events;

/// <summary>
/// Trace qu'un handler a déjà traité un événement : la clé (événement, handler) rend le traitement idempotent.
/// Écrite dans la même transaction que l'effet du handler.
/// </summary>
public sealed class InboxMessage
{
    public const int HandlerMaxLength = 500;

    public Guid MessageId { get; private set; }

    public string Handler { get; private set; } = string.Empty;

    public DateTimeOffset ProcessedAt { get; private set; }

    private InboxMessage()
    {
    }

    internal static InboxMessage Create(Guid messageId, string handler, DateTimeOffset now) => new()
    {
        MessageId = messageId,
        Handler = handler,
        ProcessedAt = now,
    };
}
