using Microsoft.EntityFrameworkCore;

namespace Lab.Shared.Events;

public static class IntegrationEventModelBuilderExtensions
{
    /// <summary>
    /// Ajoute au modèle d'un module ses tables <c>outbox_messages</c> et <c>inbox_messages</c>, dans son schéma.
    /// À appeler dans <c>OnModelCreating</c> de chaque DbContext de module.
    /// </summary>
    public static ModelBuilder ApplyIntegrationEventTables(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<OutboxMessage>(outbox =>
        {
            outbox.ToTable("outbox_messages");
            outbox.HasKey(message => message.Id);
            outbox.Property(message => message.Id).ValueGeneratedNever();
            outbox.Property(message => message.Type).HasMaxLength(OutboxMessage.TypeMaxLength).IsRequired();
            outbox.Property(message => message.Content).HasColumnType("jsonb").IsRequired();
            outbox.Property(message => message.Error).HasMaxLength(OutboxMessage.ErrorMaxLength);
            // Index partiel : seuls les messages en attente sont indexés, l'index reste petit quel que soit l'historique.
            outbox.HasIndex(message => message.OccurredAt).HasFilter("\"ProcessedAt\" IS NULL");
        });

        modelBuilder.Entity<InboxMessage>(inbox =>
        {
            inbox.ToTable("inbox_messages");
            inbox.HasKey(message => new { message.MessageId, message.Handler });
            inbox.Property(message => message.Handler).HasMaxLength(InboxMessage.HandlerMaxLength);
        });

        return modelBuilder;
    }
}
