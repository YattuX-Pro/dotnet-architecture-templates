using Lab.Domain.Abstractions;
using Lab.Infrastructure.Persistence.Contexts;
using Lab.Infrastructure.Persistence.UnitsOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("La chaîne de connexion 'ConnectionStrings:Database' est absente.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        // Scoped : une instance par requête HTTP. Les dépôts ne sont pas enregistrés ici :
        // le Unit of Work les crée lui-même avec son AppDbContext, et les services y accèdent
        // par lui (unitOfWork.Items). Un seul SaveChanges enregistre tout ce que la requête a préparé.
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

        return services;
    }
}
