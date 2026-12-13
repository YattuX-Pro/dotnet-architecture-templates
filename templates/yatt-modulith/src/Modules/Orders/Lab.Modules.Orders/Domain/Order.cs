using Lab.Shared.Exceptions;

namespace Lab.Modules.Orders.Domain;

/// <summary>
/// Commande d'un article du catalogue. Le module garde une copie du titre au moment de la commande :
/// il ne lit jamais les tables du catalogue, et la commande reste lisible si l'article change ensuite.
/// </summary>
internal sealed class Order
{
    public const int MaxQuantity = 1000;

    public Guid Id { get; private set; }

    public Guid ItemId { get; private set; }

    public string ItemTitle { get; private set; } = string.Empty;

    public int Quantity { get; private set; }

    public DateTimeOffset PlacedAt { get; private set; }

    // Constructeur réservé à EF Core.
    private Order()
    {
    }

    public static Order Place(Guid itemId, string itemTitle, int quantity, DateTimeOffset now)
    {
        if (itemId == Guid.Empty)
        {
            throw new DomainException("L'article est obligatoire.");
        }

        if (quantity is < 1 or > MaxQuantity)
        {
            throw new DomainException($"La quantité doit être comprise entre 1 et {MaxQuantity}.");
        }

        return new Order
        {
            Id = Guid.CreateVersion7(now),
            ItemId = itemId,
            ItemTitle = itemTitle,
            Quantity = quantity,
            PlacedAt = now,
        };
    }
}
