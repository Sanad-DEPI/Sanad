using SANAD.Domain.Entities;
using SANAD.Domain.Enums;

namespace SANAD.Application.Features.Payouts;

public interface IPayoutRepository
{
    /// <summary>Loads a tracked payout with its approvals.</summary>
    Task<Payout?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Payout>> GetAsync(
        IReadOnlyCollection<PayoutStatus>? statuses,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>True when the case has a payout that is not yet executed.</summary>
    Task<bool> HasOpenPayoutForCaseAsync(Guid caseId, Guid? excludedPayoutId, CancellationToken cancellationToken = default);

    Task<DateTime?> GetLastExecutedAtAsync(Guid caseId, Guid? excludedPayoutId, CancellationToken cancellationToken = default);

    /// <summary>Donations minus fees, refunds and payouts. Allocations do not reserve money.</summary>
    Task<decimal> GetAvailableBalanceAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the work in one serializable database transaction so two payouts cannot both pass
    /// the balance check. Providers without transactions (the in-memory test store) just run it.
    /// </summary>
    Task<T> InSerializableTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default);

    Task AddAsync(Payout payout, CancellationToken cancellationToken = default);

    Task AddApprovalAsync(PayoutApproval approval, CancellationToken cancellationToken = default);

    /// <summary>The allocation amounts reserved to fund this payout.</summary>
    Task<IReadOnlyList<PayoutAllocationSource>> GetAllocationSourcesAsync(
        Guid payoutId,
        CancellationToken cancellationToken = default);

    /// <summary>Records that the payout consumed the sourced allocation amounts.</summary>
    Task AddAllocationConsumptionsAsync(
        IReadOnlyCollection<AllocationConsumption> consumptions,
        CancellationToken cancellationToken = default);

    Task AddLedgerEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
