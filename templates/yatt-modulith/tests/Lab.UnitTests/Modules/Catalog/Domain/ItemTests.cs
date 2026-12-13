using Lab.Modules.Catalog.Domain;
using Lab.Shared.Exceptions;

namespace Lab.UnitTests.Modules.Catalog.Domain;

// Tests du domaine : aucune base, aucun framework web.
public sealed class ItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_avec_un_titre_valide_retire_les_espaces()
    {
        var item = Item.Create("  Écrire l'ADR-0001  ", Now);

        item.Title.ShouldBe("Écrire l'ADR-0001");
        item.CreatedAt.ShouldBe(Now);
        item.Id.ShouldNotBe(Guid.Empty);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_sans_titre_est_refuse(string title)
    {
        Should.Throw<DomainException>(() => Item.Create(title, Now));
    }

    [Fact]
    public void Create_avec_un_titre_trop_long_est_refuse()
    {
        var title = new string('a', Item.TitleMaxLength + 1);

        Should.Throw<DomainException>(() => Item.Create(title, Now));
    }

    [Fact]
    public void RecordOrder_additionne_les_quantites_commandees()
    {
        var item = Item.Create("Article", Now);

        item.RecordOrder(2);
        item.RecordOrder(3);

        item.OrderedQuantity.ShouldBe(5);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RecordOrder_refuse_une_quantite_non_positive(int quantity)
    {
        var item = Item.Create("Article", Now);

        Should.Throw<DomainException>(() => item.RecordOrder(quantity)).Message.ShouldBe("La quantité commandée doit être positive.");
    }
}
