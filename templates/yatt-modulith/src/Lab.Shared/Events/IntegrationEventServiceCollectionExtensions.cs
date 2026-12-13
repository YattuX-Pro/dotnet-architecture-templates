using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lab.Shared.Events;

public static class IntegrationEventServiceCollectionExtensions
{
    /// <summary>Enregistre la livraison des événements de l'outbox d'un module (appelé par AddModuleDatabase).</summary>
    internal static IServiceCollection AddOutbox<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        if (!services.Any(descriptor => descriptor.ServiceType == typeof(IntegrationEventTypeRegistry)))
        {
            services.AddOptions<OutboxOptions>()
                .BindConfiguration(OutboxOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddSingleton<IntegrationEventTypeRegistry>();
            services.TryAddSingleton(TimeProvider.System);
        }

        services.AddScoped<OutboxDispatcher<TContext>>();
        services.AddHostedService<OutboxProcessor<TContext>>();
        return services;
    }
}
