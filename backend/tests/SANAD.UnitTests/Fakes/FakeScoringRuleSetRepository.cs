using SANAD.Application.Features.ScoringRules;
using SANAD.Domain.Entities;

namespace SANAD.UnitTests.Fakes;

public sealed class FakeScoringRuleSetRepository : IScoringRuleSetRepository
{
    private readonly List<ScoringRuleSet> _items = [];

    public IReadOnlyList<ScoringRuleSet> Items => _items;

    public Task<ScoringRuleSet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.FirstOrDefault(item => item.Id == id));

    public Task<ScoringRuleSet?> GetActiveAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.FirstOrDefault(item =>
            item.IsActive &&
            item.ReviewedAt is not null &&
            item.ReviewOutcome == SANAD.Domain.Constants.ScoringReviewOutcome.Approved &&
            item.ActivatedAt is not null));

    public Task<IReadOnlyList<ScoringRuleSet>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ScoringRuleSet>>(_items.OrderByDescending(item => item.Version).ToList());

    public Task AddDraftAsync(ScoringRuleSet ruleSet, CancellationToken cancellationToken = default)
    {
        ruleSet.Version = _items.Count == 0 ? 1 : _items.Max(item => item.Version) + 1;
        _items.Add(ruleSet);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task ActivateAsync(ScoringRuleSet ruleSet, CancellationToken cancellationToken = default)
    {
        foreach (var existing in _items)
        {
            existing.IsActive = false;
        }

        ruleSet.IsActive = true;
        return Task.CompletedTask;
    }
}