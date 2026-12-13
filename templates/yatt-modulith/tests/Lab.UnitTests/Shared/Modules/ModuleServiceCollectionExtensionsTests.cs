using FluentValidation;
using Lab.Modules.Catalog;
using Lab.Modules.Catalog.Features.CreateItem;
using Lab.Modules.Catalog.Features.GetItem;
using Lab.Modules.Catalog.IntegrationEvents;
using Lab.Modules.Orders;
using Lab.Modules.Orders.Contracts;
using Lab.Modules.Orders.Features.PlaceOrder;
using Lab.Shared.Endpoints;
using Lab.Shared.Events;
using Lab.Shared.Messaging;
using Lab.Shared.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.UnitTests.Shared.Modules;

public sealed class ModuleServiceCollectionExtensionsTests
{
    [Fact]
    public void Enregistre_les_handlers_validateurs_et_endpoints_internes_d_un_module()
    {
        var services = new ServiceCollection().AddModuleComponents(typeof(CatalogModule).Assembly);

        services.ShouldContain(service => service.ServiceType == typeof(IRequestHandler<CreateItemCommand, CreateItemResponse>)
            && service.ImplementationType == typeof(CreateItemHandler));
        services.ShouldContain(service => service.ServiceType == typeof(IRequestHandler<GetItemQuery, GetItemResponse>)
            && service.ImplementationType == typeof(GetItemHandler));
        services.ShouldContain(service => service.ServiceType == typeof(IValidator<CreateItemCommand>)
            && service.ImplementationType == typeof(CreateItemValidator));
        services.ShouldContain(service => service.ServiceType == typeof(IEndpoint)
            && service.ImplementationType == typeof(CreateItemEndpoint));
    }

    [Fact]
    public void N_enregistre_que_les_composants_du_module_demande()
    {
        var services = new ServiceCollection().AddModuleComponents(typeof(OrdersModule).Assembly);

        services.ShouldContain(service => service.ImplementationType == typeof(PlaceOrderHandler));
        services.ShouldNotContain(service => service.ImplementationType == typeof(CreateItemHandler));
    }

    [Fact]
    public void Un_module_enregistre_deux_fois_n_a_qu_un_endpoint_par_slice()
    {
        var services = new ServiceCollection()
            .AddModuleComponents(typeof(CatalogModule).Assembly)
            .AddModuleComponents(typeof(CatalogModule).Assembly);

        services.Where(service => service.ServiceType == typeof(IEndpoint))
            .Select(service => service.ImplementationType)
            .ShouldBeUnique();
    }

    [Fact]
    public void Enregistre_les_handlers_d_evenements_et_leurs_abonnements()
    {
        var services = new ServiceCollection().AddModuleComponents(typeof(CatalogModule).Assembly);

        services.ShouldContain(service => service.ServiceType == typeof(IIntegrationEventHandler<OrderPlacedIntegrationEvent>)
            && service.ImplementationType == typeof(OrderPlacedHandler));
        services.ShouldContain(service => service.ServiceType == typeof(IntegrationEventSubscription)
            && ((IntegrationEventSubscription)service.ImplementationInstance!).EventType == typeof(OrderPlacedIntegrationEvent));
    }
}
