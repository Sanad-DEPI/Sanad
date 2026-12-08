using SANAD.Domain.Enums;

namespace SANAD.Domain.Entities;

public sealed class SpecificNeedPurchase
{
    public Guid Id { get; set; }

    public Guid CaseId { get; set; }

    public Guid NeedId { get; set; }

    public decimal Amount { get; set; }

    public SpecificNeedPurchaseStatus Status { get; set; }

    public string RequestedById { get; set; } = string.Empty;

    public DateTime RequestedAt { get; set; }

    public string? PurchasedById { get; set; }

    public DateTime? PurchasedAt { get; set; }

    public string? Reference { get; set; }

    public ICollection<SpecificNeedPurchaseSource> Sources { get; set; } = new List<SpecificNeedPurchaseSource>();

    public void MarkPurchased(string actorId, string reference, DateTime purchasedAt)
    {
        if (Status != SpecificNeedPurchaseStatus.Requested)
        {
            throw new InvalidOperationException("Only a requested purchase can be completed.");
        }

        if (string.IsNullOrWhiteSpace(actorId) || string.IsNullOrWhiteSpace(reference))
        {
            throw new InvalidOperationException("A purchasing user and purchase reference are required.");
        }

        Status = SpecificNeedPurchaseStatus.Purchased;
        PurchasedById = actorId;
        PurchasedAt = purchasedAt;
        Reference = reference.Trim();
    }

    public void Cancel()
    {
        if (Status == SpecificNeedPurchaseStatus.Requested)
        {
            Status = SpecificNeedPurchaseStatus.Cancelled;
        }
    }
}
