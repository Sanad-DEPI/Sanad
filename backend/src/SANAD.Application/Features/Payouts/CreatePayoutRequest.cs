using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Payouts;

public sealed class CreatePayoutRequest
{
    [Required]
    public Guid CaseId { get; set; }

    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; set; }

    /// <summary>Bank, Wallet, or Cash.</summary>
    [Required]
    [StringLength(32)]
    public string Method { get; set; } = string.Empty;

    /// <summary>True when this is the last payout for the case; executing it closes the case.</summary>
    public bool IsFinal { get; set; }
}
