using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugTracker.Data.Configurations;

public class FixVerificationConfiguration : IEntityTypeConfiguration<FixVerification>
{
    // Настраивает проверки исправлений: ключ, дата проверки, результат строкой, причина возврата до 1000 символов, тестировщик без каскадного удаления.
    public void Configure(EntityTypeBuilder<FixVerification> builder)
    {
        builder.HasKey(v => v.Id);

        builder.Property(v => v.ReturnReason)
            .HasMaxLength(1000);

        builder.Property(v => v.VerifiedAt)
            .IsRequired();

        builder.Property(v => v.Result)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.HasOne(v => v.Tester)
            .WithMany()
            .HasForeignKey(v => v.TesterId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
