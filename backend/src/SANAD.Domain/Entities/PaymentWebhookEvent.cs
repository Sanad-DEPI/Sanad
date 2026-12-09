namespace SANAD.Domain.Entities;

/// <summary>
/// A verified gateway callback that has been accepted for processing. The unique index on
/// (Gateway, GatewayRef, PayloadHash) is the database-level guard against replaying the same
/// event, including two concurrent deliveries of it. Financial record: never physically deleted.
/// </summary>
public sealed class PaymentWebhookEvent
{
    public Guid Id { get; set; }

    public string Gateway { get; set; } = string.Empty;

    public string GatewayRef { get; set; } = string.Empty;

    public string PayloadHash { get; set; } = string.Empty;

    public DateTime ReceivedAt { get; set; }
}
