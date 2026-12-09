using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Payouts;

public sealed class PayoutDecisionRequest
{
    /// <summary>Required when the Payout Auditor returns a payout.</summary>
    [StringLength(1000)]
    public string? Comment { get; set; }
}
