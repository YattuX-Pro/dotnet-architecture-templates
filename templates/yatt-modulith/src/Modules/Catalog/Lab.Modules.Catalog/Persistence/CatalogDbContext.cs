using Lab.Modules.Catalog.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Catalog.Persistence;

/// <summary>Les données du module Catalog, dans le schéma <see cref="CatalogModule.Schema"/>.</summary>
internal sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(CatalogModule.Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
    }
}
