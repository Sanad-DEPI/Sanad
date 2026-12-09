using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Payouts;

public sealed class ExecutePayoutRequest
{
    [Required]
    [StringLength(100)]
    public string Reference { get; set; } = string.Empty;
}
