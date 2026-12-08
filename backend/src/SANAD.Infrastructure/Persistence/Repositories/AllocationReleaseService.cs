using Microsoft.EntityFrameworkCore;
using SANAD.Application.Features.Allocations;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;

namespace SANAD.Infrastructure.Persistence.Repositories;

/// <summary>
/// Reverses outstanding allocation balances for a refunded donation or a withdrawn case.
/// Only money that is neither consumed (executed payout or completed purchase) nor reserved by an
/// open payout/purchase is released; the allocation rows and their ledger entries stay intact.
/// </summary>
public sealed class AllocationReleaseService(AppDbContext db, TimeProvider clock) : IAllocationReleaseService
{
    public Task<int> ReleaseDonationAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        InTransactionAsync(
            () => ReleaseAsync(donationId, caseId: null, AllocationReleaseReason.Refund, cancellationToken),
            cancellationToken);

    public Task<int> ReleaseCaseWithdrawalAsync(Guid caseId, CancellationToken cancellationToken = default) =>
        InTransactionAsync(async () =>
        {
            // Cancelling the open payouts first releases their reservation of the allocations;
            // executed payouts are financial history and are never cancelled or reversed.
            var openPayouts = await db.Payouts
                .Include(payout => payout.AllocationSources)
                .Where(payout => payout.CaseId == caseId &&
                                 payout.Status != PayoutStatus.Executed &&
                                 payout.Status != PayoutStatus.Cancelled)
                .ToListAsync(cancellationToken);

            foreach (var payout in openPayouts)
            {
                payout.CancelForCaseWithdrawal();
            }

            if (openPayouts.Count > 0)
            {
                await db.SaveChangesAsync(cancellationToken);
            }

            return await ReleaseAsync(donationId: null, caseId, AllocationReleaseReason.Withdrawal, cancellationToken);
        }, cancellationToken);

    private async Task<int> ReleaseAsync(
        Guid? donationId,
        Guid? caseId,
        AllocationReleaseReason reason,
        CancellationToken cancellationToken)
    {
        var allocations = await db.DonationAllocations
            .Where(allocation => donationId.HasValue
                ? allocation.DonationId == donationId.Value
                : allocation.CaseId == caseId!.Value)
            .ToListAsync(cancellationToken);

        if (allocations.Count == 0)
        {
            return 0;
        }

        var allocationIds = allocations.Select(allocation => allocation.Id).ToList();

        var consumed = await db.AllocationConsumptions
            .Where(item => allocationIds.Contains(item.AllocationId))
            .GroupBy(item => item.AllocationId)
            .Select(group => new { AllocationId = group.Key, Amount = group.Sum(item => item.Amount) })
            .ToDictionaryAsync(row => row.AllocationId, row => row.Amount, cancellationToken);

        var released = await db.AllocationReleases
            .Where(item => allocationIds.Contains(item.AllocationId))
            .GroupBy(item => item.AllocationId)
            .Select(group => new { AllocationId = group.Key, Amount = group.Sum(item => item.Amount) })
            .ToDictionaryAsync(row => row.AllocationId, row => row.Amount, cancellationToken);

        var payoutReserved = await (
                from source in db.PayoutAllocationSources
                join payout in db.Payouts on source.PayoutId equals payout.Id
                where allocationIds.Contains(source.AllocationId) &&
                      payout.Status != PayoutStatus.Executed &&
                      payout.Status != PayoutStatus.Cancelled
                group source by source.AllocationId into grouped
                select new { AllocationId = grouped.Key, Amount = grouped.Sum(source => source.Amount) })
            .ToDictionaryAsync(row => row.AllocationId, row => row.Amount, cancellationToken);

        var purchaseReserved = await (
                from source in db.SpecificNeedPurchaseSources
                join purchase in db.SpecificNeedPurchases on source.PurchaseId equals purchase.Id
                where allocationIds.Contains(source.AllocationId) &&
                      purchase.Status == SpecificNeedPurchaseStatus.Requested
                group source by source.AllocationId into grouped
                select new { AllocationId = grouped.Key, Amount = grouped.Sum(source => source.Amount) })
            .ToDictionaryAsync(row => row.AllocationId, row => row.Amount, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var referenceId = donationId ?? caseId!.Value;
        var written = 0;

        foreach (var allocation in allocations)
        {
            var outstanding = allocation.Amount
                - consumed.GetValueOrDefault(allocation.Id)
                - released.GetValueOrDefault(allocation.Id)
                - payoutReserved.GetValueOrDefault(allocation.Id)
                - purchaseReserved.GetValueOrDefault(allocation.Id);

            if (outstanding <= 0m)
            {
                continue;
            }

            db.AllocationReleases.Add(new AllocationRelease
            {
                Id = Guid.NewGuid(),
                AllocationId = allocation.Id,
                Reason = reason,
                ReferenceId = referenceId,
                Amount = outstanding,
                ReleasedAt = now
            });

            written++;
        }

        if (written > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return written;
    }

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        // Reuse an ambient transaction when the caller already opened one, so a refund or a
        // withdrawal and its releases commit together.
        if (!db.Database.IsRelational() || db.Database.CurrentTransaction is not null)
        {
            return await work();
        }

        return await db.ExecuteInSerializableTransactionAsync(work, cancellationToken);
    }
}
