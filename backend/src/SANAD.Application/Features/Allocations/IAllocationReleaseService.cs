namespace SANAD.Application.Features.Allocations;

/// <summary>
/// Releases outstanding allocation balances when the funding source goes away. Only amounts that
/// are neither consumed (paid out or purchased) nor reserved by an open payout/purchase are
/// released, so financial history and committed money are preserved.
/// </summary>
public interface IAllocationReleaseService
{
    /// <summary>Releases unconsumed allocations of a refunded donation. Returns rows written.</summary>
    Task<int> ReleaseDonationAsync(Guid donationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels open payouts for the case, then releases its unconsumed allocations. Executed
    /// payouts and consumed amounts are never reversed. Returns release rows written.
    /// </summary>
    Task<int> ReleaseCaseWithdrawalAsync(Guid caseId, CancellationToken cancellationToken = default);
}
