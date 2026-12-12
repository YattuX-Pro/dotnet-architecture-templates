using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Common.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("La chaîne de connexion 'ConnectionStrings:Database' est absente.");

        // Scoped : un AppDbContext par requête HTTP, partagé par le handler et ses éventuels services.
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

        return services;
    }
}
