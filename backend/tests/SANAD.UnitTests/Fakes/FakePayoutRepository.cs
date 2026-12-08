using SANAD.Application.Features.Payouts;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;

namespace SANAD.UnitTests.Fakes;

internal sealed class FakePayoutRepository : IPayoutRepository
{
    public List<Payout> Payouts { get; } = [];

    public List<PayoutApproval> Approvals { get; } = [];

    public List<LedgerEntry> Ledger { get; } = [];

    public int SaveCount { get; private set; }

    /// <summary>When set, the next save fails as if someone else changed the payout first.</summary>
    public bool FailNextSaveWithConcurrency { get; set; }

    public Task<Payout?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Payouts.FirstOrDefault(item => item.Id == id));

    public Task<IReadOnlyList<Payout>> GetAsync(
        IReadOnlyCollection<PayoutStatus>? statuses,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Payout> query = Payouts;
        if (statuses is not null)
        {
            query = query.Where(item => statuses.Contains(item.Status));
        }

        return Task.FromResult<IReadOnlyList<Payout>>(query.Skip((page - 1) * pageSize).Take(pageSize).ToList());
    }

    public Task<bool> HasOpenPayoutForCaseAsync(Guid caseId, Guid? excludedPayoutId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Payouts.Any(item =>
            item.CaseId == caseId && item.Status != PayoutStatus.Executed && item.Id != excludedPayoutId));

    public Task<DateTime?> GetLastExecutedAtAsync(Guid caseId, Guid? excludedPayoutId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Payouts
            .Where(item => item.CaseId == caseId && item.Status == PayoutStatus.Executed && item.Id != excludedPayoutId)
            .Select(item => item.ExecutedAt)
            .Max());

    // Same rule as the real repository: allocations do not reserve money.
    public Task<decimal> GetAvailableBalanceAsync(CancellationToken cancellationToken = default)
    {
        var incoming = Ledger.Where(item => item.EntryType == LedgerEntryType.Donation).Sum(item => item.Amount);
        var outgoing = Ledger
            .Where(item => item.EntryType is LedgerEntryType.Fee or LedgerEntryType.Refund or LedgerEntryType.Payout)
            .Sum(item => item.Amount);
        return Task.FromResult(incoming - outgoing);
    }

    public Task<T> InSerializableTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default) =>
        work();

    public Task AddAsync(Payout payout, CancellationToken cancellationToken = default)
    {
        Payouts.Add(payout);
        return Task.CompletedTask;
    }

    public Task AddApprovalAsync(PayoutApproval approval, CancellationToken cancellationToken = default)
    {
        Approvals.Add(approval);
        return Task.CompletedTask;
    }

    public List<PayoutAllocationSource> AllocationSources { get; } = [];

    public List<AllocationConsumption> Consumptions { get; } = [];

    public Task<IReadOnlyList<PayoutAllocationSource>> GetAllocationSourcesAsync(
        Guid payoutId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PayoutAllocationSource>>(
            AllocationSources.Where(source => source.PayoutId == payoutId).ToList());

    public Task AddAllocationConsumptionsAsync(
        IReadOnlyCollection<AllocationConsumption> consumptions,
        CancellationToken cancellationToken = default)
    {
        Consumptions.AddRange(consumptions);
        return Task.CompletedTask;
    }

    public Task AddLedgerEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default)
    {
        Ledger.Add(entry);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (FailNextSaveWithConcurrency)
        {
            FailNextSaveWithConcurrency = false;
            throw new PayoutConcurrencyException();
        }

        SaveCount++;
        return Task.CompletedTask;
    }
}
