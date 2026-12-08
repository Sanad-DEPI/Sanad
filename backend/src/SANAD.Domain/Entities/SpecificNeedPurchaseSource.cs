namespace SANAD.Domain.Entities;

public sealed class SpecificNeedPurchaseSource
{
    public Guid Id { get; set; }

    public Guid PurchaseId { get; set; }

    public Guid AllocationId { get; set; }

    public decimal Amount { get; set; }
}
