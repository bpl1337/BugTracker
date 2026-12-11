using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class ReleaseConfiguration : IEntityTypeConfiguration<Release>
{
    // Настраивает таблицу релизов: ключ, обязательные версия (до 50) и признак выпуска, уникальный индекс (ProjectId, Version), чтобы версии в проекте не повторялись.
    public void Configure(EntityTypeBuilder<Release> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Version)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(r => r.IsReleased)
            .IsRequired();

        builder.HasIndex(r => new { r.ProjectId, r.Version })
            .IsUnique();
    }
}
