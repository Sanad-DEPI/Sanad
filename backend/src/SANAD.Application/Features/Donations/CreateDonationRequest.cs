using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Donations;

public sealed class CreateDonationRequest
{
    [Required]
    public Guid? CategoryId { get; init; }

    [Required]
    [Range(typeof(decimal), "0.01", "999999999.99")]
    public decimal? Amount { get; init; }

    public string? PaymentMethod { get; init; }
}
