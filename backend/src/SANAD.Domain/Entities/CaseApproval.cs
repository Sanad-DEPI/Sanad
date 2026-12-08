namespace SANAD.Domain.Entities;

/// <summary>
/// Append-only record of a role decision in the case approval chain.
/// Does not replace CASESTATUSHISTORY; status transitions remain separate.
/// </summary>
public sealed class CaseApproval
{
    public Guid Id { get; set; }

    public Guid CaseId { get; set; }

    public Case? Case { get; set; }

    public Guid? SubmissionCycleId { get; set; }

    public Guid? ScoreResultId { get; set; }

    public string? EligibilityRecommendation { get; set; }

    public required string ActorId { get; set; }

    public required string Step { get; set; }

    public required string Decision { get; set; }

    public string? Comment { get; set; }

    public DateTime DecidedAt { get; set; }
}
