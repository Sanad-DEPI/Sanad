using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents", table =>
        {
            // ERD rule: IsDeleted = true requires DeletedAt, IsDeleted = false requires NULL.
            table.HasCheckConstraint(
                "CK_Documents_SoftDelete",
                "([IsDeleted] = 1 AND [DeletedAt] IS NOT NULL) OR ([IsDeleted] = 0 AND [DeletedAt] IS NULL)");

            table.HasCheckConstraint(
                "CK_Documents_Type",
                $"[Type] IN ({SqlList(DocumentType.All)})");

            table.HasCheckConstraint(
                "CK_Documents_Status",
                $"[Status] IN ({SqlList(DocumentStatus.All)})");

            // A rejected document must carry a reason (requirements FR-DOC-3).
            table.HasCheckConstraint(
                "CK_Documents_RejectionReason",
                "[Status] <> 'Rejected' OR ([RejectionReason] IS NOT NULL AND LEN([RejectionReason]) > 0)");
        });

        builder.HasKey(document => document.Id);

        builder.Property(document => document.Type)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(document => document.FilePath)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(document => document.FileHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(document => document.UploadedById)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(document => document.UploadedAt)
            .IsRequired();

        builder.Property(document => document.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(document => document.ReviewedById)
            .IsRequired(false)
            .HasMaxLength(450);

        builder.Property(document => document.ReviewedAt)
            .IsRequired(false);

        // The maximum length is our own choice; the ERD does not define it.
        builder.Property(document => document.RejectionReason)
            .IsRequired(false)
            .HasMaxLength(1000);

        builder.Property(document => document.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(document => document.DeletedAt)
            .IsRequired(false);

        builder.Property(document => document.DeletedById)
            .IsRequired(false)
            .HasMaxLength(450);

        // Module 1 owns Case; we only reference it. No cascade delete.
        builder.HasOne<Case>()
            .WithMany()
            .HasForeignKey(document => document.CaseId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<FamilyMember>()
            .WithMany()
            .HasForeignKey(document => document.FamilyMemberId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Document>()
            .WithMany()
            .HasForeignKey(document => document.ReplacesDocumentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Identity user keys are strings.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(document => document.UploadedById)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(document => document.ReviewedById)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(document => document.DeletedById)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(document => document.CaseId);
        builder.HasIndex(document => new
        {
            document.CaseId,
            document.Type,
            document.FamilyMemberId,
            document.UploadedAt
        });
        builder.HasIndex(document => document.ReplacesDocumentId)
            .IsUnique()
            .HasFilter("[ReplacesDocumentId] IS NOT NULL");

        builder.HasQueryFilter(document => !document.IsDeleted);
    }

    private static string SqlList(IEnumerable<string> values) =>
        string.Join(", ", values.Select(value => $"'{value}'"));
}