using SANAD.Domain.Enums;

namespace SANAD.Domain.Entities;

public sealed class AllocationConsumption
{
    public Guid Id { get; set; }

    public Guid AllocationId { get; set; }

    public AllocationConsumptionType Type { get; set; }

    public Guid? PayoutId { get; set; }

    public Guid? SpecificNeedPurchaseId { get; set; }

    public decimal Amount { get; set; }

    public DateTime ConsumedAt { get; set; }
}
