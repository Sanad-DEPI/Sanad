using SANAD.Domain.Enums;

namespace SANAD.Domain.Entities;

/// <summary>
/// One immutable decision in a payout's approval chain (DR-15). Never updated or deleted.
/// </summary>
public class PayoutApproval
{
    public Guid Id { get; set; }

    public Guid PayoutId { get; set; }

    public Payout? Payout { get; set; }

    public PayoutApprovalStep Step { get; set; }

    /// <summary>Identity user id (string) of the actor. FK to AspNetUsers.</summary>
    public string ActorId { get; set; } = string.Empty;

    public PayoutApprovalDecision Decision { get; set; }

    public string? Comment { get; set; }

    public DateTime DecidedAt { get; set; }
}
