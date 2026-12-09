using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Payouts;

public sealed class AuthorizePayoutRequest
{
    /// <summary>Optional. The Manager may set a lower amount when funds do not cover the full need.</summary>
    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Amount must be greater than zero.")]
    public decimal? Amount { get; set; }

    /// <summary>Optional. Marks (or unmarks) this payout as the last one for the case.</summary>
    public bool? IsFinal { get; set; }
}
