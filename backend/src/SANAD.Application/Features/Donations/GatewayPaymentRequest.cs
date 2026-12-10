namespace SANAD.Application.Features.Donations;

public sealed record GatewayPaymentRequest(Guid DonationId, decimal Amount, string Currency, int? ExpirySeconds = null, string PaymentMethod = "card");
