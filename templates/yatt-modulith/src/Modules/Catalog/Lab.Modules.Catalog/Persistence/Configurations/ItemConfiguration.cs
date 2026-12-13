using Lab.Modules.Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Modules.Catalog.Persistence.Configurations;

internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("items");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Title).HasMaxLength(Item.TitleMaxLength).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.Property(item => item.OrderedQuantity).IsRequired();

        // La règle « deux éléments ne portent pas le même titre » est garantie par la base, pas seulement par le handler :
        // deux requêtes simultanées passeraient toutes les deux la vérification du handler avant d'écrire.
        builder.HasIndex(item => item.Title).IsUnique();
    }
}
