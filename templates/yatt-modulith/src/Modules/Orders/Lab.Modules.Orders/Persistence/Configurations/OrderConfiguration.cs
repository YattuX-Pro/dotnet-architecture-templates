using Lab.Modules.Orders.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Modules.Orders.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        // Pas de clé étrangère vers catalog.items : un module ne lie pas ses tables à celles d'un autre.
        builder.Property(order => order.ItemId).IsRequired();
        builder.Property(order => order.ItemTitle).HasMaxLength(200).IsRequired();
        builder.Property(order => order.Quantity).IsRequired();
        builder.Property(order => order.PlacedAt).IsRequired();
        builder.HasIndex(order => order.ItemId);
    }
}
