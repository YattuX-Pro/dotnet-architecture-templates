using Lab.Modules.Orders.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Orders.Persistence;

/// <summary>Les données du module Orders, dans le schéma <see cref="OrdersModule.Schema"/>.</summary>
internal sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(OrdersModule.Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrdersDbContext).Assembly);
    }
}
