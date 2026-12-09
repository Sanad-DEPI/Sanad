namespace SANAD.Domain.Models;

public sealed class PaymentTransaction
{
    private PaymentTransaction()
    {
    }

    public Guid Id { get; private set; }
    public Guid DonationId { get; private set; }
    public string Gateway { get; private set; } = string.Empty;
    public string GatewayRef { get; private set; } = string.Empty;
    public string? GatewayTransactionId { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public string? PayloadHash { get; private set; }
    public DateTime? WebhookReceivedAt { get; private set; }

    public static PaymentTransaction Create(Guid donationId, string gateway, string gatewayRef, string status)
    {
        if (donationId == Guid.Empty)
        {
            throw new ArgumentException("Donation id is required.", nameof(donationId));
        }

        RequireText(gateway, nameof(gateway));
        RequireText(gatewayRef, nameof(gatewayRef));
        RequireText(status, nameof(status));

        return new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            DonationId = donationId,
            Gateway = gateway,
            GatewayRef = gatewayRef,
            Status = status
        };
    }

    public void RecordWebhook(string status, string payloadHash, DateTime receivedAt, string? gatewayTransactionId = null)
    {
        RequireText(status, nameof(status));
        RequireText(payloadHash, nameof(payloadHash));

        Status = status;
        PayloadHash = payloadHash;
        WebhookReceivedAt = receivedAt;

        if (!string.IsNullOrWhiteSpace(gatewayTransactionId))
        {
            GatewayTransactionId = gatewayTransactionId;
        }
    }

    private static void RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }
    }
}
