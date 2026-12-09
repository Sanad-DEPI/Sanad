namespace SANAD.Domain.Entities;

public sealed class PayoutCancellation
{
    public Guid Id { get; set; }

    public Guid PayoutId { get; set; }

    public string ActorId { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public DateTime CancelledAt { get; set; }
}
