using Lab.Modules.Orders.Domain;
using Lab.Shared.Exceptions;

namespace Lab.UnitTests.Modules.Orders.Domain;

public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid ItemId = Guid.CreateVersion7();

    [Fact]
    public void Place_cree_une_commande_avec_une_copie_du_titre()
    {
        var order = Order.Place(ItemId, "Lab 01", 3, Now);

        order.Id.ShouldNotBe(Guid.Empty);
        order.ItemId.ShouldBe(ItemId);
        order.ItemTitle.ShouldBe("Lab 01");
        order.Quantity.ShouldBe(3);
        order.PlacedAt.ShouldBe(Now);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(Order.MaxQuantity + 1)]
    public void Place_refuse_une_quantite_hors_limites(int quantity)
    {
        var exception = Should.Throw<DomainException>(() => Order.Place(ItemId, "Lab 01", quantity, Now));

        exception.Message.ShouldBe($"La quantité doit être comprise entre 1 et {Order.MaxQuantity}.");
    }

    [Fact]
    public void Place_refuse_un_article_vide()
    {
        Should.Throw<DomainException>(() => Order.Place(Guid.Empty, "Lab 01", 1, Now))
            .Message.ShouldBe("L'article est obligatoire.");
    }
}
