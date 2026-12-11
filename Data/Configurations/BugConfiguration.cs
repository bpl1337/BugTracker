using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class BugConfiguration : IEntityTypeConfiguration<Bug>
{
    // Настраивает таблицу багов: уникальный индекс (ProjectId, Number), enum-ы строками, связи без каскада к людям и релизам, каскадное удаление комментариев и истории.
    public void Configure(EntityTypeBuilder<Bug> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Number)
            .IsRequired();

        builder.HasIndex(b => new { b.ProjectId, b.Number })
            .IsUnique();

        builder.Property(b => b.Title)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(b => b.Description)
            .IsRequired();

        builder.Property(b => b.StepsToReproduce)
            .IsRequired();

        builder.Property(b => b.ExpectedResult)
            .IsRequired();

        builder.Property(b => b.ActualResult)
            .IsRequired();

        builder.Property(b => b.PriorityNote)
            .HasMaxLength(500);

        builder.Property(b => b.RejectionComment)
            .HasMaxLength(1000);

        builder.Property(b => b.CreatedAt)
            .IsRequired();

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(b => b.Severity)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(b => b.Priority)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(b => b.PriorityBasis)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(b => b.RejectionReason)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasOne(b => b.Author)
            .WithMany()
            .HasForeignKey(b => b.AuthorId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.Assignee)
            .WithMany()
            .HasForeignKey(b => b.AssigneeId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.TriagedBy)
            .WithMany()
            .HasForeignKey(b => b.TriagedById)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.FoundIn)
            .WithMany()
            .HasForeignKey(b => b.FoundInId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.PlannedIn)
            .WithMany()
            .HasForeignKey(b => b.PlannedInId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.FixedIn)
            .WithMany()
            .HasForeignKey(b => b.FixedInId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.DuplicateOf)
            .WithMany()
            .HasForeignKey(b => b.DuplicateOfId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(b => b.Comments)
            .WithOne()
            .HasForeignKey(c => c.BugId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.History)
            .WithOne()
            .HasForeignKey(h => h.BugId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.Attachments)
            .WithOne()
            .HasForeignKey(a => a.BugId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.CodeChanges)
            .WithMany()
            .UsingEntity(j => j.ToTable("BugCodeChanges"));

        builder.HasMany(b => b.Verifications)
            .WithOne()
            .HasForeignKey(v => v.BugId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
