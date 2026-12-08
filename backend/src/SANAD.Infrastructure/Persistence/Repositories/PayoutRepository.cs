using System.Data;
using Microsoft.EntityFrameworkCore;
using SANAD.Application.Features.Payouts;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;

namespace SANAD.Infrastructure.Persistence.Repositories;

public sealed class PayoutRepository(AppDbContext context) : IPayoutRepository
{
    public async Task<Payout?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Payouts
            .Include(payout => payout.Approvals)
            .FirstOrDefaultAsync(payout => payout.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Payout>> GetAsync(
        IReadOnlyCollection<PayoutStatus>? statuses,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Payouts
            .AsNoTracking()
            .Include(payout => payout.Approvals)
            .AsQueryable();

        if (statuses is not null)
        {
            var wanted = statuses.ToList();
            query = query.Where(payout => wanted.Contains(payout.Status));
        }

        return await query
            .OrderByDescending(payout => payout.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasOpenPayoutForCaseAsync(
        Guid caseId,
        Guid? excludedPayoutId,
        CancellationToken cancellationToken = default)
    {
        return await context.Payouts.AnyAsync(
            payout => payout.CaseId == caseId &&
                      payout.Status != PayoutStatus.Executed &&
                      payout.Id != excludedPayoutId,
            cancellationToken);
    }

    public async Task<DateTime?> GetLastExecutedAtAsync(
        Guid caseId,
        Guid? excludedPayoutId,
        CancellationToken cancellationToken = default)
    {
        return await context.Payouts
            .Where(payout => payout.CaseId == caseId &&
                             payout.Status == PayoutStatus.Executed &&
                             payout.Id != excludedPayoutId)
            .Select(payout => payout.ExecutedAt)
            .MaxAsync(cancellationToken);
    }

    public async Task<decimal> GetAvailableBalanceAsync(CancellationToken cancellationToken = default)
    {
        var outgoingTypes = new List<LedgerEntryType>
        {
            LedgerEntryType.Fee,
            LedgerEntryType.Refund,
            LedgerEntryType.Payout
        };

        var incoming = await context.LedgerEntries
            .AsNoTracking()
            .Where(entry => entry.EntryType == LedgerEntryType.Donation)
            .SumAsync(entry => (decimal?)entry.Amount, cancellationToken) ?? 0m;

        // Allocations are links for impact reporting only, so they never reduce the balance.
        var outgoing = await context.LedgerEntries
            .AsNoTracking()
            .Where(entry => outgoingTypes.Contains(entry.EntryType))
            .SumAsync(entry => (decimal?)entry.Amount, cancellationToken) ?? 0m;

        return incoming - outgoing;
    }

    public async Task<T> InSerializableTransactionAsync<T>(
        Func<Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        // The in-memory test store has no transactions, so it just runs the work.
        if (!context.Database.IsRelational())
        {
            return await work();
        }

        await using var transaction = await context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task AddAsync(Payout payout, CancellationToken cancellationToken = default)
    {
        await context.Payouts.AddAsync(payout, cancellationToken);
    }

    public async Task AddApprovalAsync(PayoutApproval approval, CancellationToken cancellationToken = default)
    {
        await context.PayoutApprovals.AddAsync(approval, cancellationToken);
    }

    public async Task<IReadOnlyList<PayoutAllocationSource>> GetAllocationSourcesAsync(
        Guid payoutId,
        CancellationToken cancellationToken = default) =>
        await context.PayoutAllocationSources
            .AsNoTracking()
            .Where(source => source.PayoutId == payoutId)
            .ToListAsync(cancellationToken);

    public async Task AddAllocationConsumptionsAsync(
        IReadOnlyCollection<AllocationConsumption> consumptions,
        CancellationToken cancellationToken = default)
    {
        await context.AllocationConsumptions.AddRangeAsync(consumptions, cancellationToken);
    }

    public async Task AddLedgerEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default)
    {
        await context.LedgerEntries.AddAsync(entry, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PayoutConcurrencyException();
        }
    }
}
