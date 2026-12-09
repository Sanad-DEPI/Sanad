namespace SANAD.Application.Features.Donations;

public interface IPaymentWebhookService
{
    Task<WebhookOutcome> HandleAsync(
        string payload,
        IReadOnlyDictionary<string, string> parameters,
        CancellationToken cancellationToken = default);

    Task<WebhookOutcome> HandleVerifiedAsync(
        GatewayWebhookEvent webhookEvent,
        string payload,
        CancellationToken cancellationToken = default);
}
