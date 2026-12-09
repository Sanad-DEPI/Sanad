namespace SANAD.Application.Features.Allocations;

/// <summary>Links a donation to an anonymous case and need. Never carries family identity.</summary>
public sealed record AllocationDto(
    Guid Id,
    Guid DonationId,
    Guid CaseId,
    Guid? NeedId,
    decimal Amount,
    DateTime AllocatedAt);

public sealed record AllocationRunResultDto(
    int AllocationsCreated,
    decimal TotalAllocated,
    IReadOnlyList<AllocationDto> Allocations);
