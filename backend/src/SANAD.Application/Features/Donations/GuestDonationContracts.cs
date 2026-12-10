using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Donations;

/// <summary>
/// Guest donation request (FR-PAY-5, FR-ROLE-13). A guest has no Donor account and cannot select
/// a donation category; the donation always targets the general fund.
/// </summary>
public sealed class CreateGuestDonationRequest
{
    [Required]
    [Range(typeof(decimal), "0.01", "999999999.99")]
    public decimal? Amount { get; init; }

    [Required]
    [EmailAddress]
    [StringLength(320)]
    public string? ReceiptEmail { get; init; }

    public string? PaymentMethod { get; init; }
}

/// <summary>
/// Guest donation checkout session. The receipt token is the only way to read this guest receipt;
/// it is returned once and is not derived from personal data.
/// </summary>
public sealed record GuestDonationResponse(
    Guid DonationId,
    string PaymentUrl,
    decimal Amount,
    decimal FeeAmount,
    string Currency,
    DateTime ExpiresAt,
    string ReceiptToken);

/// <summary>
/// Persisted receipt view for a successful donation (FR-PAY-10). It does not change payment state
/// and contains no card data. The receipt number is stable for the donation.
/// </summary>
public sealed record DonationReceiptDto(
    Guid DonationId,
    string ReceiptNumber,
    string DonorDisplayName,
    string Purpose,
    decimal Amount,
    decimal FeeAmount,
    string Currency,
    string Status,
    DateTime CreatedAt,
    DateTime? ConfirmedAt,
    string OrganizationName);
