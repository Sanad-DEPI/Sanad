using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Donations;

public sealed class SimulatePaymentRequest
{
    [Required]
    [StringLength(200)]
    public string? GatewayRef { get; init; }

    [Required]
    public bool? Succeeded { get; init; }
}
