using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class CodeChangeConfiguration : IEntityTypeConfiguration<CodeChange>
{
    // Настраивает таблицу изменений кода: ключ, обязательная ссылка (до 1000 символов) и тип изменения, хранимый строкой; нужно для привязки исправлений к багам.
    public void Configure(EntityTypeBuilder<CodeChange> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Url)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(c => c.Kind)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
    }
}
