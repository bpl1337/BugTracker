using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class HistoryEntryConfiguration : IEntityTypeConfiguration<HistoryEntry>
{
    // Настраивает записи истории бага: ключ, обязательные дата и поле, старое и новое значения до 1000 символов, автор без каскада; нужно для аудита изменений.
    public void Configure(EntityTypeBuilder<HistoryEntry> builder)
    {
        builder.HasKey(h => h.Id);

        builder.Property(h => h.ChangedAt)
            .IsRequired();

        builder.Property(h => h.Field)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(h => h.OldValue)
            .HasMaxLength(1000);

        builder.Property(h => h.NewValue)
            .HasMaxLength(1000);

        builder.HasOne(h => h.Actor)
            .WithMany()
            .HasForeignKey(h => h.ActorId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
