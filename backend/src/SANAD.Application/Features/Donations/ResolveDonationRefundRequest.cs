using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Donations;

public sealed class ResolveDonationRefundRequest
{
    [Required]
    public bool? ConfirmedRefunded { get; set; }

    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string Reason { get; set; } = string.Empty;
}
