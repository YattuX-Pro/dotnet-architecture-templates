using Lab.IntegrationTests.Fixtures;
using Lab.Modules.Orders.Contracts;
using Lab.Shared.Events;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Events;

/// <summary>Une API avec, en plus, un abonné à OrderPlaced qui échoue toujours, et deux tentatives au plus.</summary>
public sealed class FailingSubscriberApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Outbox:MaxAttempts", "2");
        builder.ConfigureTestServices(services =>
            services.AddScoped<IIntegrationEventHandler<OrderPlacedIntegrationEvent>, AlwaysFailingHandler>());
    }

    private sealed class AlwaysFailingHandler : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
    {
        public Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Service de notification indisponible.");
    }
}
