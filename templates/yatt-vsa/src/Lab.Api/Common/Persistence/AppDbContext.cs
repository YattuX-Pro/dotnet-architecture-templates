using Lab.Api.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Common.Persistence;

/// <summary>
/// Le seul accès aux données : les handlers des slices l'injectent directement et écrivent leurs
/// requêtes LINQ, sans dépôt ni Unit of Work. Un <c>SaveChangesAsync</c> par commande.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
