using FluentValidation;
using Lab.Application.Behaviors;
using Lab.Application.Messaging.Interfaces;
using Lab.Application.Messaging.Senders;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ISender, Sender>();
        AddRequestHandlers(services);

        // Enregistre chaque validateur (classe AbstractValidator<T>) rangé à côté de sa commande.
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Pipeline : chaque message traverse ces comportements, dans cet ordre, avant son handler.
        // Pour en ajouter un (validation, transaction...), ajoutez une ligne ici : aucun handler ne change.
        // 1. LoggingBehavior à l'extérieur : il journalise tout, y compris les requêtes refusées par la validation.
        // 2. ValidationBehavior ensuite : une requête invalide n'atteint jamais le handler.
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }

    // Enregistre chaque classe qui implémente IRequestHandler<,> : un nouveau handler est pris en compte
    // sans toucher à ce fichier.
    private static void AddRequestHandlers(IServiceCollection services)
    {
        var handlers = typeof(DependencyInjection).Assembly.GetTypes()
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
