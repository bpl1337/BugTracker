using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    // Настраивает уведомления: ключ, текст до 500 символов, тип строкой, каскадное удаление при удалении бага и индекс (UserId, IsRead) для быстрой выборки непрочитанных.
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Text)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(n => n.CreatedAt)
            .IsRequired();

        builder.Property(n => n.IsRead)
            .IsRequired();

        builder.Property(n => n.Kind)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.HasOne(n => n.Bug)
            .WithMany()
            .HasForeignKey(n => n.BugId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(n => new { n.UserId, n.IsRead });
    }
}
