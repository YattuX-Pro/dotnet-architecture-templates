using Lab.Shared.Exceptions;

namespace Lab.Modules.Catalog.Domain;

/// <summary>
/// Entité d'exemple. Remplacez-la par le premier agrégat de votre solution
/// (Project, Ticket, Order...) en gardant le même principe : l'état ne change
/// que par des méthodes qui vérifient les règles métier.
/// </summary>
internal sealed class Item
{
    public const int TitleMaxLength = 200;

    public Guid Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    // Constructeur réservé à EF Core.
    private Item()
    {
    }

    public static Item Create(string title, DateTimeOffset now)
    {
        var item = new Item
        {
            Id = Guid.CreateVersion7(now),
            CreatedAt = now,
        };
        item.Rename(title);
        return item;
    }

    public void Rename(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("Le titre est obligatoire.");
        }

        var trimmed = title.Trim();
        if (trimmed.Length > TitleMaxLength)
        {
            throw new DomainException($"Le titre ne doit pas dépasser {TitleMaxLength} caractères.");
        }

        Title = trimmed;
    }
}
