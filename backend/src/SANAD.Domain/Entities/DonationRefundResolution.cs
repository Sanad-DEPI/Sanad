namespace SANAD.Domain.Entities;

public sealed class DonationRefundResolution
{
    public Guid Id { get; set; }

    public Guid DonationId { get; set; }

    public string ActorId { get; set; } = string.Empty;

    public bool ConfirmedRefunded { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTime ResolvedAt { get; set; }
}
