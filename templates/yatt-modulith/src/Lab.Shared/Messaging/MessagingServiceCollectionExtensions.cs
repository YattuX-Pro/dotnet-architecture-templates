using Lab.Shared.Behaviors;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Shared.Messaging;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre le médiateur et le pipeline commun à tous les modules.
    /// Les handlers et validateurs de chaque module sont enregistrés par AddModuleComponents().
    /// </summary>
    public static IServiceCollection AddMessaging(this IServiceCollection services)
    {
        services.AddScoped<ISender, Sender>();

        // Pipeline : chaque message traverse ces comportements, dans cet ordre, avant son handler.
        // 1. LoggingBehavior à l'extérieur : il journalise tout, y compris les requêtes refusées par la validation.
        // 2. ValidationBehavior ensuite : une requête invalide n'atteint jamais le handler.
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
