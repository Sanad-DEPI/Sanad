namespace SANAD.Application.Features.Reports;

/// <summary>
/// Manager dashboard reporting. Every number is computed from persisted data; no sample or
/// hardcoded statistics are returned. Reporting is read-only and dashboard-based: PDF reports,
/// downloads, and exports are out of scope.
///
/// The optional period filters records by their own creation timestamp (UTC). Case records use
/// SubmittedAt, because a draft case has no submission event yet. Counts always describe the
/// current status of the records that fall inside the period.
/// </summary>
public sealed record DashboardPeriodDto(DateTime? FromUtc, DateTime? ToUtc);

public sealed record CaseStatusCountDto(string Status, int Count);

public sealed record DonationSummaryDto(
    int TotalCount,
    int SucceededCount,
    int PendingCount,
    int FailedCount,
    int RefundRequestedCount,
    int RefundedCount,
    decimal SucceededAmount,
    decimal PendingAmount,
    decimal FailedAmount,
    decimal RefundedAmount,
    int GuestCount,
    decimal GuestAmount);

/// <summary>
/// Financial view of the general fund.
/// TotalFunds = succeeded donations minus gateway fees for the period.
/// TotalAllocated = allocations created in the period.
/// ConsumedAmount = allocation amounts already paid out or spent on a purchase.
/// ReservedAmount = allocation amounts held by payouts and purchases that are still open.
/// UnallocatedAmount follows the allocation engine for succeeded donations created in the period:
/// Amount - FeeAmount - allocations + releases, floored at zero per donation.
/// </summary>
public sealed record AllocationSummaryDto(
    decimal TotalFunds,
    decimal TotalAllocated,
    int AllocationCount,
    decimal ConsumedAmount,
    decimal ReservedAmount,
    decimal UnallocatedAmount);

public sealed record PayoutSummaryDto(
    int TotalCount,
    int Requested,
    int Authorized,
    int AuditApproved,
    int Executed,
    int Returned,
    int Failed,
    int Cancelled,
    int RequiresReconciliationCount,
    decimal ExecutedAmount);

/// <summary>
/// Funding state of specific needs in the period. FullyFundedCount compares FundedAmount with
/// EstimatedPrice; PartiallyFundedCount is a need with some funding but less than its price;
/// UnfundedCount is a priced need with no funding yet.
/// </summary>
public sealed record NeedSummaryDto(
    int OpenCount,
    int FundedCount,
    int PurchasedCount,
    int ClosedCount,
    int FullyFundedCount,
    int PartiallyFundedCount,
    int UnfundedCount,
    decimal EstimatedTotal,
    decimal FundedTotal);

public sealed record DocumentSummaryDto(int TotalCount, int PendingReviewCount, int VerifiedCount, int RejectedCount);

public sealed record NotificationSummaryDto(int QueuedCount, int SentCount, int FailedCount);

public sealed record AuditSummaryDto(int TotalCount);

/// <summary>
/// Operational work that needs Manager attention. PendingNeedsCount counts Open specific needs:
/// SANAD has no separate needs-assessment state, so an Open need is the item still to be funded
/// or purchased. This summary repeats figures from the detailed sections for quick reading.
/// </summary>
public sealed record OperationalSummaryDto(
    int PendingCaseReviews,
    int PendingDocumentReviews,
    int PendingNeedsCount,
    int PendingPayoutApprovals,
    int PayoutsRequiringReconciliation,
    int FailedNotifications);

public sealed record DashboardSummaryDto(
    DateTime GeneratedAtUtc,
    DashboardPeriodDto Period,
    int TotalFamilies,
    int ActiveFamilies,
    int TotalCases,
    int CasesAwaitingReview,
    int CasesRequiringCorrection,
    int EligibleCases,
    IReadOnlyList<CaseStatusCountDto> CasesByStatus,
    DonationSummaryDto Donations,
    AllocationSummaryDto Allocations,
    PayoutSummaryDto Payouts,
    NeedSummaryDto SpecificNeeds,
    DocumentSummaryDto Documents,
    NotificationSummaryDto Notifications,
    OperationalSummaryDto Operational,
    AuditSummaryDto AuditLogs);

public interface IDashboardReportService
{
    /// <summary>
    /// Builds the Manager dashboard. Both bounds are UTC: fromUtc is inclusive and toUtc is
    /// exclusive. A null bound leaves that side of the range open.
    /// </summary>
    Task<DashboardSummaryDto> GetSummaryAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken cancellationToken = default);
}
