namespace SANAD.Domain.Entities;

/// <summary>
/// Links a donation to a case and, optionally, one of that case's specific needs.
/// Financial record: never physically deleted.
/// </summary>
public class DonationAllocation
{
    public Guid Id { get; set; }

    /// <summary>FK to DONATION (owned by Module 3).</summary>
    public Guid DonationId { get; set; }

    /// <summary>FK to CASE (owned by Module 1). Required.</summary>
    public Guid CaseId { get; set; }

    /// <summary>FK to SPECIFICNEED (owned by Module 2). If set, the need must belong to CaseId (DR-17).</summary>
    public Guid? NeedId { get; set; }

    public decimal Amount { get; set; }

    public DateTime AllocatedAt { get; set; }
}
