namespace SANAD.Domain.Entities;

public sealed class PayoutAllocationSource
{
    public Guid Id { get; set; }

    public Guid PayoutId { get; set; }

    public Guid AllocationId { get; set; }

    public decimal Amount { get; set; }
}
