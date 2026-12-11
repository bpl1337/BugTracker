using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class ProjectMembershipConfiguration : IEntityTypeConfiguration<ProjectMembership>
{
    // Настраивает участие в проекте: TPH с дискриминатором Role и уникальный индекс (ProjectId, UserId) только для активных, чтобы не было дублей.
    public void Configure(EntityTypeBuilder<ProjectMembership> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.IsActive)
            .IsRequired();

        builder.HasDiscriminator<string>("Role")
            .HasValue<Teamlead>("Teamlead")
            .HasValue<Developer>("Developer")
            .HasValue<Tester>("Tester");

        builder.HasIndex(m => new { m.ProjectId, m.UserId })
            .IsUnique()
            .HasFilter("\"IsActive\" = true");
    }
}
