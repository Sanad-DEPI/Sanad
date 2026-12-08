namespace SANAD.Application.Features.ScoringRules;

public interface IScoringRuleSetService
{
    Task<ScoringRuleSetDto> CreateAsync(
        CreateScoringRuleSetRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>Manager edits a Draft rule set. Review and approval are cleared.</summary>
    Task<ScoringRuleSetDto?> UpdateDraftAsync(
        Guid id,
        UpdateScoringRuleSetRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>Auditor records the review outcome and comments.</summary>
    Task<ScoringRuleSetDto?> ReviewAsync(
        Guid id,
        ReviewScoringRuleSetRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>Manager approves a rule set that the Auditor accepted.</summary>
    Task<ScoringRuleSetDto?> ApproveAsync(
        Guid id,
        string actorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>Manager activates an approved rule set. Requires confirmation.</summary>
    Task<ScoringRuleSetDto?> ActivateAsync(
        Guid id,
        string actorUserId,
        bool confirmed,
        CancellationToken cancellationToken = default);

    Task<ScoringRuleSetDto?> GetActiveAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScoringRuleSetDto>> ListAsync(CancellationToken cancellationToken = default);
}
