namespace SANAD.Application.Features.Scoring;

public interface IScoringService
{
    /// <summary>
    /// Scores a Verified case with the active rule set. Returns null when the case does not exist.
    /// Invalid data or state throws ArgumentException, which the API maps to HTTP 400.
    /// </summary>
    Task<ScoreResultDto?> CalculateAsync(Guid caseId, CancellationToken cancellationToken = default);

    Task<ScoreResultDto?> RecalculateAsync(
        Guid caseId,
        string actorUserId,
        string reason,
        CancellationToken cancellationToken = default);

    Task RefreshDailyAsync(CancellationToken cancellationToken = default);

    /// <summary>The most recent result of a case, or null when there is none.</summary>
    Task<ScoreResultDto?> GetLatestAsync(Guid caseId, CancellationToken cancellationToken = default);
}