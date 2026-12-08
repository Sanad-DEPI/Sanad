using SANAD.Domain.Enums;

namespace SANAD.Domain.Entities;

public sealed class AllocationRelease
{
    public Guid Id { get; set; }

    public Guid AllocationId { get; set; }

    public AllocationReleaseReason Reason { get; set; }

    public Guid ReferenceId { get; set; }

    public decimal Amount { get; set; }

    public DateTime ReleasedAt { get; set; }
}
