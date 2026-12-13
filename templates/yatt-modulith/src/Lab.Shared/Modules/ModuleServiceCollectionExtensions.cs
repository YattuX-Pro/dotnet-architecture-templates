using System.Reflection;
using FluentValidation;
using Lab.Shared.Endpoints;
using Lab.Shared.Events;
using Lab.Shared.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lab.Shared.Modules;

public static class ModuleServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre les handlers, validateurs, endpoints et handlers d'événements d'un module, y compris ses types internes.
    /// Chaque module l'appelle depuis sa méthode Add&lt;Module&gt;Module() ; une nouvelle slice est prise
    /// en compte sans toucher à ce fichier.
    /// </summary>
    public static IServiceCollection AddModuleComponents(this IServiceCollection services, Assembly moduleAssembly)
    {
        ArgumentNullException.ThrowIfNull(moduleAssembly);

        var types = moduleAssembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .ToList();

        foreach (var handler in types)
        {
            var contracts = handler.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>));
            foreach (var contract in contracts)
            {
                services.AddScoped(contract, handler);
            }
        }

        foreach (var handler in types)
        {
            var subscriptions = handler.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>));
            foreach (var subscription in subscriptions)
            {
                services.AddScoped(subscription, handler);
                services.AddSingleton(new IntegrationEventSubscription(subscription.GetGenericArguments()[0]));
            }
        }

        services.AddValidatorsFromAssembly(moduleAssembly, includeInternalTypes: true);
        services.TryAddEnumerable(types
            .Where(type => type.IsAssignableTo(typeof(IEndpoint)))
            .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type)));

        return services;
    }
}
