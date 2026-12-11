using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    // Настраивает таблицу вложений: ключ, обязательные имя файла (до 255) и путь хранения (до 1000), размер, тип вложения хранится строкой; нужно для корректной схемы БД.
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(a => a.StoragePath)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(a => a.SizeBytes)
            .IsRequired();

        builder.Property(a => a.Kind)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
    }
}
