namespace SANAD.Application.Features.Donations;

public sealed record GatewayWebhookEvent(
    string GatewayRef,
    bool Succeeded,
    bool Ignore = false,
    string? GatewayTransactionId = null);
