namespace SANAD.Application.Features.Donations;

public sealed record CreateDonationResponse(
    Guid DonationId,
    string PaymentUrl,
    decimal Amount,
    decimal FeeAmount,
    string Currency,
    DateTime ExpiresAt);
