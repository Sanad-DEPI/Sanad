namespace SANAD.Application.Features.Scoring;

/// <summary>
/// Scoring result returned to the Manager. The survey inputs (InputsJson) are not exposed.
/// </summary>
public sealed record ScoreResultDto(
    Guid Id,
    Guid CaseId,
    Guid RuleSetId,
    Guid? SubmissionCycleId,
    decimal? FinancialScore,
    decimal? SocialScore,
    decimal? HealthScore,
    decimal? EducationScore,
    decimal? BaseScore,
    int? WaitDays,
    decimal? WaitFactor,
    decimal? PriorityScore,
    string? PriorityBand,
    decimal? EligibilityThreshold,
    string? EligibilityRecommendation,
    DateTime CalculatedAt);