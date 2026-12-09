using Microsoft.EntityFrameworkCore;
using SANAD.Application.Features.Reports;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Infrastructure.Persistence;

namespace SANAD.Infrastructure.Services;

/// <summary>
/// Manager dashboard reporting. Every value is aggregated in the database from persisted records;
/// nothing is hardcoded or sampled, and no file is generated. Soft-deleted rows are excluded through
/// the model query filters. The optional period uses UTC and filters each record by its own creation
/// timestamp, with an exclusive upper bound.
/// </summary>
public sealed class DashboardReportService(AppDbContext db, TimeProvider clock) : IDashboardReportService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        // UTC half-open bounds. Open sides use the DateTime limits so every query is a plain
        // SQL comparison and an unfiltered request still returns the overall summary.
        var rangeFrom = fromUtc ?? DateTime.MinValue;
        var rangeTo = toUtc ?? DateTime.MaxValue;

        var totalFamilies = await db.Families
            .IgnoreQueryFilters()
            .Where(family => family.CreatedAt >= rangeFrom && family.CreatedAt < rangeTo)
            .CountAsync(cancellationToken);
        var activeFamilies = await db.Families
            .Where(family => family.CreatedAt >= rangeFrom && family.CreatedAt < rangeTo)
            .CountAsync(cancellationToken);

        // A draft case has no submission event, so a period applies to SubmittedAt. Without a
        // period every case counts, including drafts that were never submitted.
        var cases = db.Cases.AsNoTracking().AsQueryable();
        if (fromUtc.HasValue || toUtc.HasValue)
        {
            cases = cases.Where(caseEntity =>
                caseEntity.SubmittedAt != null &&
                caseEntity.SubmittedAt >= rangeFrom &&
                caseEntity.SubmittedAt < rangeTo);
        }

        var casesByStatus = await BuildCaseStatusCountsAsync(cases, cancellationToken);
        var eligibleCases = await cases.CountAsync(
            caseEntity => caseEntity.Status == CaseStatus.Verified &&
                          db.CaseApprovals.Any(approval =>
                              approval.CaseId == caseEntity.Id &&
                              approval.Step == CaseApprovalStep.Eligibility &&
                              approval.Decision == CaseApprovalDecision.Approved),
            cancellationToken);

        var donations = await BuildDonationSummaryAsync(rangeFrom, rangeTo, cancellationToken);
        var allocations = await BuildAllocationSummaryAsync(rangeFrom, rangeTo, cancellationToken);
        var payouts = await BuildPayoutSummaryAsync(rangeFrom, rangeTo, cancellationToken);
        var needs = await BuildNeedSummaryAsync(rangeFrom, rangeTo, cancellationToken);
        var documents = await BuildDocumentSummaryAsync(rangeFrom, rangeTo, cancellationToken);
        var notifications = await BuildNotificationSummaryAsync(rangeFrom, rangeTo, cancellationToken);
        var auditLogs = await db.Set<AuditLog>()
            .Where(log => log.At >= rangeFrom && log.At < rangeTo)
            .CountAsync(cancellationToken);

        int CountOfStatus(string status) =>
            casesByStatus.FirstOrDefault(row => row.Status == status)?.Count ?? 0;

        var awaitingReview = CountOfStatus(CaseStatus.PendingReview);

        var operational = new OperationalSummaryDto(
            awaitingReview,
            documents.PendingReviewCount,
            needs.OpenCount,
            payouts.Requested + payouts.Authorized,
            payouts.RequiresReconciliationCount,
            notifications.FailedCount);

        return new DashboardSummaryDto(
            clock.GetUtcNow().UtcDateTime,
            new DashboardPeriodDto(fromUtc, toUtc),
            totalFamilies,
            activeFamilies,
            casesByStatus.Sum(row => row.Count),
            awaitingReview,
            CountOfStatus(CaseStatus.Rejected),
            eligibleCases,
            casesByStatus,
            donations,
            allocations,
            payouts,
            needs,
            documents,
            notifications,
            operational,
            new AuditSummaryDto(auditLogs));
    }

    // Case counts keep the approved status order so the dashboard does not reshuffle between refreshes.
    private static async Task<IReadOnlyList<CaseStatusCountDto>> BuildCaseStatusCountsAsync(
        IQueryable<Case> cases,
        CancellationToken ct)
    {
        var grouped = await cases
            .GroupBy(caseEntity => caseEntity.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(ct);

        var counts = CaseStatus.All.ToDictionary(
            status => status,
            status => grouped.FirstOrDefault(row => row.Status == status)?.Count ?? 0,
            StringComparer.Ordinal);

        // A status outside the approved list would indicate a data problem; surface it rather than hide it.
        foreach (var unknown in grouped.Where(row => !counts.ContainsKey(row.Status)))
        {
            counts[unknown.Status] = unknown.Count;
        }

        return counts
            .OrderBy(entry =>
            {
                var index = Array.IndexOf(CaseStatus.All, entry.Key);
                return index < 0 ? int.MaxValue : index;
            })
            .Select(entry => new CaseStatusCountDto(entry.Key, entry.Value))
            .ToArray();
    }

    private async Task<DonationSummaryDto> BuildDonationSummaryAsync(DateTime rangeFrom, DateTime rangeTo, CancellationToken ct)
    {
        var donations = db.Donations
            .AsNoTracking()
            .Where(donation => donation.CreatedAt >= rangeFrom && donation.CreatedAt < rangeTo);

        var grouped = await donations
            .GroupBy(donation => donation.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count(),
                Amount = group.Sum(donation => donation.Amount)
            })
            .ToListAsync(ct);

        var guest = await donations
            .Where(donation => donation.DonorId == null && donation.Status == DonationStatus.Succeeded)
            .GroupBy(donation => donation.Status)
            .Select(group => new { Count = group.Count(), Amount = group.Sum(donation => donation.Amount) })
            .FirstOrDefaultAsync(ct);

        int CountOf(params DonationStatus[] statuses) =>
            grouped.Where(row => statuses.Contains(row.Status)).Sum(row => row.Count);

        decimal AmountOf(params DonationStatus[] statuses) =>
            grouped.Where(row => statuses.Contains(row.Status)).Sum(row => row.Amount);

        return new DonationSummaryDto(
            grouped.Sum(row => row.Count),
            CountOf(DonationStatus.Succeeded),
            CountOf(DonationStatus.Pending),
            CountOf(DonationStatus.Failed),
            CountOf(DonationStatus.RefundPending, DonationStatus.RefundReview),
            CountOf(DonationStatus.Refunded),
            AmountOf(DonationStatus.Succeeded),
            AmountOf(DonationStatus.Pending),
            AmountOf(DonationStatus.Failed),
            AmountOf(DonationStatus.Refunded),
            guest?.Count ?? 0,
            guest?.Amount ?? 0m);
    }

    private async Task<AllocationSummaryDto> BuildAllocationSummaryAsync(
        DateTime rangeFrom,
        DateTime rangeTo,
        CancellationToken ct)
    {
        var allocationCount = await db.DonationAllocations
            .Where(allocation => allocation.AllocatedAt >= rangeFrom && allocation.AllocatedAt < rangeTo)
            .CountAsync(ct);
        var totalAllocated = await db.DonationAllocations
            .Where(allocation => allocation.AllocatedAt >= rangeFrom && allocation.AllocatedAt < rangeTo)
            .SumAsync(allocation => (decimal?)allocation.Amount, ct) ?? 0m;

        var consumed = await db.AllocationConsumptions
            .Where(consumption => consumption.ConsumedAt >= rangeFrom && consumption.ConsumedAt < rangeTo)
            .SumAsync(consumption => (decimal?)consumption.Amount, ct) ?? 0m;

        // A reservation is an allocation held by a payout or a purchase that has not settled yet.
        // Executed and cancelled payouts no longer hold money, and the same rule is used by
        // AllocationReleaseService when it computes the outstanding amount of an allocation.
        var payoutReserved = await (
                from source in db.PayoutAllocationSources.AsNoTracking()
                join payout in db.Payouts.AsNoTracking() on source.PayoutId equals payout.Id
                where payout.Status != PayoutStatus.Executed &&
                      payout.Status != PayoutStatus.Cancelled &&
                      payout.CreatedAt >= rangeFrom &&
                      payout.CreatedAt < rangeTo
                select source.Amount)
            .SumAsync(amount => (decimal?)amount, ct) ?? 0m;

        var purchaseReserved = await (
                from source in db.SpecificNeedPurchaseSources.AsNoTracking()
                join purchase in db.SpecificNeedPurchases.AsNoTracking() on source.PurchaseId equals purchase.Id
                where purchase.Status == SpecificNeedPurchaseStatus.Requested &&
                      purchase.RequestedAt >= rangeFrom &&
                      purchase.RequestedAt < rangeTo
                select source.Amount)
            .SumAsync(amount => (decimal?)amount, ct) ?? 0m;

        // Only currently-succeeded donations hold allocatable money: a refunded donation is no
        // longer Succeeded, so its amount must not be subtracted again. Fees are never allocatable,
        // and released allocations return to the pool. This is the same rule the allocation engine
        // applies per donation (Amount - FeeAmount - allocated + released), clamped at zero.
        var succeeded = await db.Donations
            .AsNoTracking()
            .Where(donation =>
                donation.Status == DonationStatus.Succeeded &&
                donation.CreatedAt >= rangeFrom &&
                donation.CreatedAt < rangeTo)
            .Select(donation => new { donation.Id, donation.Amount, donation.FeeAmount })
            .ToListAsync(ct);

        var allocatedByDonation = await db.DonationAllocations
            .AsNoTracking()
            .GroupBy(allocation => allocation.DonationId)
            .Select(group => new { DonationId = group.Key, Total = group.Sum(allocation => allocation.Amount) })
            .ToDictionaryAsync(row => row.DonationId, row => row.Total, ct);

        var releasedByDonation = await (
                from release in db.AllocationReleases.AsNoTracking()
                join allocation in db.DonationAllocations.AsNoTracking() on release.AllocationId equals allocation.Id
                group release.Amount by allocation.DonationId into grouped
                select new { DonationId = grouped.Key, Total = grouped.Sum(amount => amount) })
            .ToDictionaryAsync(row => row.DonationId, row => row.Total, ct);

        var totalFunds = succeeded.Sum(donation => donation.Amount - donation.FeeAmount);
        var unallocated = succeeded.Sum(donation => Math.Max(
            0m,
            donation.Amount - donation.FeeAmount
            - allocatedByDonation.GetValueOrDefault(donation.Id)
            + releasedByDonation.GetValueOrDefault(donation.Id)));

        return new AllocationSummaryDto(
            totalFunds,
            totalAllocated,
            allocationCount,
            consumed,
            payoutReserved + purchaseReserved,
            unallocated);
    }

    private async Task<PayoutSummaryDto> BuildPayoutSummaryAsync(DateTime rangeFrom, DateTime rangeTo, CancellationToken ct)
    {
        var payouts = db.Payouts
            .AsNoTracking()
            .Where(payout => payout.CreatedAt >= rangeFrom && payout.CreatedAt < rangeTo);

        var grouped = await payouts
            .GroupBy(payout => payout.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count(),
                Amount = group.Sum(payout => payout.Amount)
            })
            .ToListAsync(ct);

        var requiresReconciliation = await payouts
            .CountAsync(payout => payout.RequiresReconciliation, ct);

        int CountOf(PayoutStatus status) =>
            grouped.FirstOrDefault(row => row.Status == status)?.Count ?? 0;

        var executedAmount = grouped
            .Where(row => row.Status == PayoutStatus.Executed)
            .Sum(row => row.Amount);

        return new PayoutSummaryDto(
            grouped.Sum(row => row.Count),
            CountOf(PayoutStatus.Requested),
            CountOf(PayoutStatus.Authorized),
            CountOf(PayoutStatus.AuditApproved),
            CountOf(PayoutStatus.Executed),
            CountOf(PayoutStatus.Returned),
            CountOf(PayoutStatus.Failed),
            CountOf(PayoutStatus.Cancelled),
            requiresReconciliation,
            executedAmount);
    }

    private async Task<NeedSummaryDto> BuildNeedSummaryAsync(DateTime rangeFrom, DateTime rangeTo, CancellationToken ct)
    {
        var needs = db.Set<SpecificNeed>()
            .AsNoTracking()
            .Where(need => need.CreatedAt >= rangeFrom && need.CreatedAt < rangeTo);

        var grouped = await needs
            .GroupBy(need => need.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count(),
                Estimated = group.Sum(need => need.EstimatedPrice),
                Funded = group.Sum(need => need.FundedAmount)
            })
            .ToListAsync(ct);

        // Funding state is measured against the priced amount, so a zero-price need is not
        // reported as a funding gap.
        var fullyFunded = await needs.CountAsync(
            need => need.EstimatedPrice > 0m && need.FundedAmount >= need.EstimatedPrice, ct);
        var partiallyFunded = await needs.CountAsync(
            need => need.EstimatedPrice > 0m && need.FundedAmount > 0m && need.FundedAmount < need.EstimatedPrice, ct);
        var unfunded = await needs.CountAsync(
            need => need.EstimatedPrice > 0m && need.FundedAmount == 0m, ct);

        int CountOf(string status) => grouped.FirstOrDefault(row => row.Status == status)?.Count ?? 0;

        return new NeedSummaryDto(
            CountOf(NeedStatus.Open),
            CountOf(NeedStatus.Funded),
            CountOf(NeedStatus.Purchased),
            CountOf(NeedStatus.Closed),
            fullyFunded,
            partiallyFunded,
            unfunded,
            grouped.Sum(row => row.Estimated),
            grouped.Sum(row => row.Funded));
    }

    private async Task<DocumentSummaryDto> BuildDocumentSummaryAsync(DateTime rangeFrom, DateTime rangeTo, CancellationToken ct)
    {
        var grouped = await db.Set<Document>()
            .AsNoTracking()
            .Where(document => document.UploadedAt >= rangeFrom && document.UploadedAt < rangeTo)
            .GroupBy(document => document.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(ct);

        int CountOf(string status) => grouped.FirstOrDefault(row => row.Status == status)?.Count ?? 0;

        return new DocumentSummaryDto(
            grouped.Sum(row => row.Count),
            CountOf(DocumentStatus.PendingReview),
            CountOf(DocumentStatus.Verified),
            CountOf(DocumentStatus.Rejected));
    }

    private async Task<NotificationSummaryDto> BuildNotificationSummaryAsync(
        DateTime rangeFrom,
        DateTime rangeTo,
        CancellationToken ct)
    {
        var grouped = await db.Set<NotificationOutbox>()
            .AsNoTracking()
            .Where(notification => notification.CreatedAt >= rangeFrom && notification.CreatedAt < rangeTo)
            .GroupBy(notification => notification.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(ct);

        int CountOf(string status) => grouped.FirstOrDefault(row => row.Status == status)?.Count ?? 0;

        return new NotificationSummaryDto(
            CountOf(NotificationStatus.Queued),
            CountOf(NotificationStatus.Sent),
            CountOf(NotificationStatus.Failed));
    }
}
