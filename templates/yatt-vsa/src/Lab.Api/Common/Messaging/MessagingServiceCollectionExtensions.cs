using System.Reflection;
using FluentValidation;
using Lab.Api.Common.Behaviors;

namespace Lab.Api.Common.Messaging;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre le médiateur, tous les handlers et validateurs de l'assembly, et le pipeline.
    /// Une nouvelle slice est prise en compte sans toucher à ce fichier.
    /// </summary>
    public static IServiceCollection AddMessaging(this IServiceCollection services)
    {
        var assembly = typeof(MessagingServiceCollectionExtensions).Assembly;

        services.AddScoped<ISender, Sender>();
        AddRequestHandlers(services, assembly);
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // Pipeline : chaque message traverse ces comportements, dans cet ordre, avant son handler.
        // 1. LoggingBehavior à l'extérieur : il journalise tout, y compris les requêtes refusées par la validation.
        // 2. ValidationBehavior ensuite : une requête invalide n'atteint jamais le handler.
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }

    private static void AddRequestHandlers(IServiceCollection services, Assembly assembly)
    {
        var handlers = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var handler in handlers)
        {
            var contracts = handler.GetInterfaces()
                .Where(contract => contract.IsGenericType
                    && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>));

            foreach (var contract in contracts)
            {
                services.AddScoped(contract, handler);
            }
        }
    }
}
