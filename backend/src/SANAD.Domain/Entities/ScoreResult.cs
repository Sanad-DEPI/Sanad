namespace SANAD.Domain.Entities;

/// <summary>
/// The result of scoring one case with one version of the scoring rules.
/// Keeps the full breakdown so the score can be audited later.
/// </summary>
public sealed class ScoreResult
{
    public Guid Id { get; set; }

    public Guid CaseId { get; set; }
    public Guid RuleSetId { get; set; }

    public decimal? FinancialScore { get; set; }
    public decimal? SocialScore { get; set; }
    public decimal? HealthScore { get; set; }
    public decimal? EducationScore { get; set; }

    public decimal? BaseScore { get; set; }
    public int? WaitDays { get; set; }
    public decimal? WaitFactor { get; set; }
    public decimal? PriorityScore { get; set; }
    public string? PriorityBand { get; set; }
    public Guid? SubmissionCycleId { get; set; }
    public decimal? EligibilityThreshold { get; set; }
    public string? EligibilityRecommendation { get; set; }
    public string CalculationSource { get; set; } = SANAD.Domain.Constants.ScoreCalculationSource.Automatic;
    public string? CalculatedById { get; set; }
    public string? RecalculationReason { get; set; }

    /// <summary>
    /// JSON snapshot of the survey values used for this calculation (requirements FR-SC-2).
    /// </summary>
    public string InputsJson { get; set; } = "{}";

    public DateTime CalculatedAt { get; set; }
}