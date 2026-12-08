using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class CaseConfiguration : IEntityTypeConfiguration<Case>
{
    public void Configure(EntityTypeBuilder<Case> builder)
    {
        builder.ToTable("Cases", table =>
        {
            table.HasCheckConstraint(
                "CK_Cases_SoftDelete",
                "([IsDeleted] = 1 AND [DeletedAt] IS NOT NULL) OR ([IsDeleted] = 0 AND [DeletedAt] IS NULL)");
            table.HasCheckConstraint(
                "CK_Cases_Status",
                $"[Status] IN ({StatusValues()})");
        });

        builder.HasKey(caseEntity => caseEntity.Id);

        builder.Property(caseEntity => caseEntity.CreatedByUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(caseEntity => caseEntity.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(caseEntity => caseEntity.SubmittedAt)
            .IsRequired(false);

        builder.Property(caseEntity => caseEntity.VerifiedAt)
            .IsRequired(false);

        builder.Property(caseEntity => caseEntity.PausedDays)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(caseEntity => caseEntity.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(caseEntity => caseEntity.DeletedAt)
            .IsRequired(false);

        builder.Property(caseEntity => caseEntity.DeletedById)
            .IsRequired(false)
            .HasMaxLength(450);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(caseEntity => caseEntity.CreatedByUserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(caseEntity => caseEntity.DeletedById)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(caseEntity => caseEntity.Family)
            .WithMany()
            .HasForeignKey(caseEntity => caseEntity.FamilyId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(caseEntity => !caseEntity.IsDeleted);

        // The one-active-case rule is also a database rule. The filtered unique index closes the
        // race between two concurrent create or submit requests for the same family.
        builder.HasIndex(caseEntity => caseEntity.FamilyId)
            .IsUnique()
            .HasDatabaseName("IX_Cases_FamilyId_ActiveUnique")
            .HasFilter($"[Status] IN ({ActiveStatusValues()})");
    }

    private static string StatusValues() =>
        string.Join(", ", CaseStatus.All.Select(status => $"'{status}'"));

    private static string ActiveStatusValues() =>
        string.Join(", ", CaseStatus.Active.Select(status => $"'{status}'"));
}
