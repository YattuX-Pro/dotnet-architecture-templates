using Lab.Modules.Orders.Contracts;
using Lab.Shared.Events;

namespace Lab.UnitTests.Shared.Events;

public sealed class IntegrationEventTypeRegistryTests
{
    [Fact]
    public void Retrouve_un_type_d_evenement_par_son_nom_complet()
    {
        var registry = new IntegrationEventTypeRegistry([new IntegrationEventSubscription(typeof(OrderPlacedIntegrationEvent))]);

        registry.Find(typeof(OrderPlacedIntegrationEvent).FullName!).ShouldBe(typeof(OrderPlacedIntegrationEvent));
    }

    [Fact]
    public void Un_evenement_sans_abonne_est_inconnu()
    {
        var registry = new IntegrationEventTypeRegistry([]);

        registry.Find(typeof(OrderPlacedIntegrationEvent).FullName!).ShouldBeNull();
    }

    [Fact]
    public void Plusieurs_abonnes_au_meme_evenement_ne_creent_qu_une_entree()
    {
        var subscription = new IntegrationEventSubscription(typeof(OrderPlacedIntegrationEvent));

        Should.NotThrow(() => new IntegrationEventTypeRegistry([subscription, subscription]));
    }
}
