using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class ScoreResultConfiguration : IEntityTypeConfiguration<ScoreResult>
{
    public void Configure(EntityTypeBuilder<ScoreResult> builder)
    {
        builder.ToTable("ScoreResults", table =>
        {
            table.HasCheckConstraint(
                "CK_ScoreResults_PriorityBand",
                $"[PriorityBand] IS NULL OR [PriorityBand] IN ({SqlList(PriorityBand.All)})");
            table.HasCheckConstraint(
                "CK_ScoreResults_EligibilityRecommendation",
                $"[EligibilityRecommendation] IS NULL OR [EligibilityRecommendation] IN ({SqlList(EligibilityRecommendation.All)})");
            table.HasCheckConstraint(
                "CK_ScoreResults_CalculationSource",
                $"[CalculationSource] IN ({SqlList(ScoreCalculationSource.All)})");
            table.HasCheckConstraint(
                "CK_ScoreResults_EligibilityThreshold",
                "([EligibilityRecommendation] IS NULL AND [EligibilityThreshold] IS NULL) OR ([EligibilityRecommendation] IS NOT NULL AND [EligibilityThreshold] IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_ScoreResults_ManualRecalculation",
                "([CalculationSource] = 'Manual' AND [CalculatedById] IS NOT NULL AND [RecalculationReason] IS NOT NULL AND LEN([RecalculationReason]) > 0) OR ([CalculationSource] = 'Automatic' AND [CalculatedById] IS NULL AND [RecalculationReason] IS NULL)");
        });

        builder.HasKey(result => result.Id);

        // Scores are 0-100 and rounded to 2 decimals (approved scoring decision 2).
        builder.Property(result => result.FinancialScore).HasPrecision(5, 2);
        builder.Property(result => result.SocialScore).HasPrecision(5, 2);
        builder.Property(result => result.HealthScore).HasPrecision(5, 2);
        builder.Property(result => result.EducationScore).HasPrecision(5, 2);
        builder.Property(result => result.BaseScore).HasPrecision(5, 2);
        builder.Property(result => result.PriorityScore).HasPrecision(5, 2);
        builder.Property(result => result.WaitFactor).HasPrecision(5, 4);
        builder.Property(result => result.EligibilityThreshold).HasPrecision(5, 2).IsRequired(false);

        builder.Property(result => result.WaitDays).IsRequired(false);
        builder.Property(result => result.PriorityBand).IsRequired(false).HasMaxLength(20);

        builder.Property(result => result.InputsJson).IsRequired();

        builder.Property(result => result.CalculatedAt).IsRequired();

        builder.Property(result => result.EligibilityRecommendation).IsRequired(false).HasMaxLength(40);
        builder.Property(result => result.CalculationSource)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue(ScoreCalculationSource.Automatic);
        builder.Property(result => result.CalculatedById).IsRequired(false).HasMaxLength(450);
        builder.Property(result => result.RecalculationReason).IsRequired(false).HasMaxLength(1000);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(result => result.CalculatedById)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Module 1 owns Case; we only reference it. No cascade delete.
        builder.HasOne<Case>()
            .WithMany()
            .HasForeignKey(result => result.CaseId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Historical results keep the rule set version they were calculated with.
        builder.HasOne<ScoringRuleSet>()
            .WithMany()
            .HasForeignKey(result => result.RuleSetId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(result => result.CaseId);
        builder.HasIndex(result => result.RuleSetId);
    }

    private static string SqlList(IEnumerable<string> values) =>
        string.Join(", ", values.Select(value => $"'{value}'"));
}