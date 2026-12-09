namespace SANAD.Application.Features.Donations;

public interface IPaymentGateway
{
    string Name { get; }

    bool SupportsSimulation { get; }

    Task<GatewayPaymentSession> CreatePaymentAsync(GatewayPaymentRequest request, CancellationToken cancellationToken = default);

    GatewayWebhookEvent? VerifyAndParseWebhook(string payload, IReadOnlyDictionary<string, string> parameters);

    Task RefundAsync(
        string gatewayRef,
        string? gatewayTransactionId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default);
}
