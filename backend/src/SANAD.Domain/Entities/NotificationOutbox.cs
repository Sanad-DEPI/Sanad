using SANAD.Domain.Constants;

namespace SANAD.Domain.Entities;

public sealed class NotificationOutbox
{
    public Guid Id { get; set; }
    public required string UserId { get; set; }
    public Guid? DonationId { get; set; }
    public Guid? PayoutId { get; set; }
    public Guid? CaseId { get; set; }
    public Guid? SpecificNeedId { get; set; }
    public required string Type { get; set; }
    public required string Channel { get; set; }
    public required string Subject { get; set; }
    public required string Body { get; set; }
    public string Status { get; set; } = NotificationStatus.Queued;
    public int Attempts { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }

    /// <summary>When the recipient read the in-app notification. Null means unread.</summary>
    public DateTime? ReadAt { get; set; }

    /// <summary>The last delivery failure, kept for diagnostics and Manager visibility.</summary>
    public string? FailureReason { get; set; }

    /// <summary>When the most recent delivery attempt started.</summary>
    public DateTime? LastAttemptAt { get; set; }

    /// <summary>
    /// Earliest time the next delivery attempt may run. The worker never dispatches before it,
    /// which is how retry backoff is enforced.
    /// </summary>
    public DateTime? NextAttemptAt { get; set; }

    public bool IsRead => ReadAt.HasValue;

    public bool HasValidReferencesForType() => Type switch
    {
        NotificationType.DonationImpact => DonationId.HasValue && PayoutId is null && CaseId is null && SpecificNeedId is null,
        NotificationType.PayoutImpact => PayoutId.HasValue && DonationId is null && CaseId is null && SpecificNeedId is null,
        NotificationType.CaseStatus => CaseId.HasValue && DonationId is null && PayoutId is null && SpecificNeedId is null,
        NotificationType.SpecificNeedCovered => SpecificNeedId.HasValue && DonationId is null && PayoutId is null && CaseId is null,
        NotificationType.MonthlyReminder => DonationId is null && PayoutId is null && CaseId is null && SpecificNeedId is null,
        _ => false
    };
}
