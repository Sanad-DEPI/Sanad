using SANAD.Domain.Entities;

namespace SANAD.Application.Features.ScoringRules;

/// <summary>
/// Persistence abstraction for scoring rule sets, implemented in Infrastructure
/// (same role as ICaseRepository in Module 1).
/// </summary>
public interface IScoringRuleSetRepository
{
    Task<ScoringRuleSet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ScoringRuleSet?> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>All rule sets, newest version first.</summary>
    Task<IReadOnlyList<ScoringRuleSet>> ListAsync(CancellationToken cancellationToken = default);

    Task AddDraftAsync(ScoringRuleSet ruleSet, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task ActivateAsync(ScoringRuleSet ruleSet, CancellationToken cancellationToken = default);
}