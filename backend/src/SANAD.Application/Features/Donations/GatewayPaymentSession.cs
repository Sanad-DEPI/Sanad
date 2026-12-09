namespace SANAD.Application.Features.Donations;

public sealed record GatewayPaymentSession(string GatewayRef, string PaymentUrl);
