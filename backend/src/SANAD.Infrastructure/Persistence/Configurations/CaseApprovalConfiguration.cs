using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class CaseApprovalConfiguration : IEntityTypeConfiguration<CaseApproval>
{
    public void Configure(EntityTypeBuilder<CaseApproval> builder)
    {
        builder.ToTable("CaseApprovals", table =>
        {
            table.HasCheckConstraint(
                "CK_CaseApprovals_Step",
                $"[Step] IN ({In(CaseApprovalStep.All)})");
            table.HasCheckConstraint(
                "CK_CaseApprovals_Decision",
                $"[Decision] IN ({In(CaseApprovalDecision.All)})");
            table.HasCheckConstraint(
                "CK_CaseApprovals_EligibilityEvidence",
                "([ScoreResultId] IS NULL AND [EligibilityRecommendation] IS NULL) OR ([Step] = 'Eligibility' AND [ScoreResultId] IS NOT NULL AND [EligibilityRecommendation] IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_CaseApprovals_EligibilityRecommendation",
                $"[EligibilityRecommendation] IS NULL OR [EligibilityRecommendation] IN ({In(EligibilityRecommendation.All)})");
        });

        builder.HasKey(approval => approval.Id);

        builder.Property(approval => approval.ActorId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(approval => approval.Step)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(approval => approval.Decision)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(approval => approval.Comment)
            .IsRequired(false)
            .HasMaxLength(1000);

        builder.Property(approval => approval.SubmissionCycleId).IsRequired(false);
        builder.Property(approval => approval.ScoreResultId).IsRequired(false);
        builder.Property(approval => approval.EligibilityRecommendation).IsRequired(false).HasMaxLength(40);

        builder.HasIndex(approval => approval.CaseId);
        builder.HasIndex(approval => new { approval.CaseId, approval.SubmissionCycleId, approval.Step })
            .IsUnique()
            .HasFilter("[SubmissionCycleId] IS NOT NULL");

        builder.HasOne(approval => approval.Case)
            .WithMany(caseEntity => caseEntity.Approvals)
            .HasForeignKey(approval => approval.CaseId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ScoreResult>()
            .WithMany()
            .HasForeignKey(approval => approval.ScoreResultId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(approval => approval.ActorId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(approval => !approval.Case!.IsDeleted);
    }

    private static string In(IEnumerable<string> values) =>
        string.Join(", ", values.Select(value => $"'{value}'"));
}
