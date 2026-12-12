using System.Reflection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lab.Api.Common.Endpoints;

public static class EndpointExtensions
{
    /// <summary>
    /// Enregistre chaque classe qui implémente <see cref="IEndpoint"/> : une nouvelle slice
    /// expose sa route sans toucher à Program.cs.
    /// </summary>
    public static IServiceCollection AddEndpoints(this IServiceCollection services)
    {
        var endpoints = typeof(EndpointExtensions).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IEndpoint)))
            .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type));

        services.TryAddEnumerable(endpoints);
        return services;
    }

    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        foreach (var endpoint in app.ServiceProvider.GetServices<IEndpoint>())
        {
            endpoint.MapEndpoint(app);
        }

        return app;
    }
}
