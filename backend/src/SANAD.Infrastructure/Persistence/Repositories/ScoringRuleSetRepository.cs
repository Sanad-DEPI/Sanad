using Microsoft.EntityFrameworkCore;
using System.Data;
using SANAD.Application.Features.ScoringRules;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Repositories;

public sealed class ScoringRuleSetRepository(AppDbContext context) : IScoringRuleSetRepository
{
    private DbSet<ScoringRuleSet> RuleSets => context.Set<ScoringRuleSet>();

    public Task<ScoringRuleSet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        RuleSets.FirstOrDefaultAsync(ruleSet => ruleSet.Id == id, cancellationToken);

    public async Task<ScoringRuleSet?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await RuleSets
            .AsNoTracking()
            .FirstOrDefaultAsync(
                ruleSet => ruleSet.IsActive &&
                           ruleSet.ReviewedAt != null &&
                           ruleSet.ReviewOutcome == ScoringReviewOutcome.Approved &&
                           ruleSet.ActivatedAt != null,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ScoringRuleSet>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await RuleSets
            .AsNoTracking()
            .OrderByDescending(ruleSet => ruleSet.Version)
            .ToListAsync(cancellationToken);
    }

    public async Task AddDraftAsync(ScoringRuleSet ruleSet, CancellationToken cancellationToken = default)
    {
        await using var transaction = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        ruleSet.Version = (await RuleSets.MaxAsync(x => (int?)x.Version, cancellationToken) ?? 0) + 1;
        RuleSets.Add(ruleSet);
        await context.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public async Task ActivateAsync(ScoringRuleSet ruleSet, CancellationToken cancellationToken = default)
    {
        await using var transaction = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var previous = await RuleSets
            .Where(item => item.IsActive && item.Id != ruleSet.Id)
            .ToListAsync(cancellationToken);

        foreach (var item in previous)
        {
            item.IsActive = false;
        }

        await context.SaveChangesAsync(cancellationToken);
        ruleSet.IsActive = true;
        await context.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
    }
}