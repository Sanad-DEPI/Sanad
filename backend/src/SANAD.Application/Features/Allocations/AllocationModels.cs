namespace SANAD.Application.Features.Allocations;

/// <summary>A confirmed donation with money still to allocate (donation minus fee minus allocated).</summary>
public sealed record UnallocatedDonation(
    Guid DonationId,
    string CategoryName,
    decimal Remaining,
    DateTime ConfirmedAt);

/// <summary>An open specific need that still has an unfunded amount.</summary>
public sealed record OpenNeed(
    Guid NeedId,
    Guid CaseId,
    string Category,
    decimal Remaining,
    bool PartialAllowed,
    DateTime CreatedAt);

public sealed record PrioritizedNeed(OpenNeed Need, decimal PriorityScore);

public sealed record PayoutFundingRequest(Guid PayoutId, Guid CaseId, decimal Amount, DateTime CreatedAt);

public sealed record PrioritizedPayoutFunding(PayoutFundingRequest Payout, decimal PriorityScore);

public sealed record PlannedAllocation(
    Guid DonationId,
    Guid? NeedId,
    Guid CaseId,
    decimal Amount,
    Guid? PayoutId = null);

public sealed record AllocationBalance(Guid AllocationId, Guid? NeedId, decimal Remaining, DateTime AllocatedAt);
