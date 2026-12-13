using Lab.Api.Common.Endpoints;
using Lab.Api.Features.Items.CreateItem;
using Lab.Api.Features.Items.GetItem;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.UnitTests.Common.Endpoints;

public sealed class EndpointExtensionsTests
{
    [Fact]
    public void AddEndpoints_enregistre_l_endpoint_de_chaque_slice_une_seule_fois()
    {
        var services = new ServiceCollection().AddEndpoints().AddEndpoints();

        var endpoints = services.Where(service => service.ServiceType == typeof(IEndpoint))
            .Select(service => service.ImplementationType)
            .ToList();

        endpoints.ShouldContain(typeof(CreateItemEndpoint));
        endpoints.ShouldContain(typeof(GetItemEndpoint));
        endpoints.ShouldBeUnique();
    }
}
