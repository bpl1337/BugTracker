using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    // Настраивает таблицу проектов: уникальный индекс по Key, токен конкурентности NextBugNumber для нумерации багов, каскадное удаление релизов и багов.
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.Key)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(p => p.Key)
            .IsUnique();

        builder.Property(p => p.RepositoryUrl)
            .HasMaxLength(500);

        builder.Property(p => p.Description)
            .HasMaxLength(2000);

        builder.Property(p => p.NextBugNumber)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Ignore(p => p.Teamlead);

        builder.HasMany(p => p.Releases)
            .WithOne(r => r.Project)
            .HasForeignKey(r => r.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.Memberships)
            .WithOne(m => m.Project)
            .HasForeignKey(m => m.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.Bugs)
            .WithOne(b => b.Project)
            .HasForeignKey(b => b.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
