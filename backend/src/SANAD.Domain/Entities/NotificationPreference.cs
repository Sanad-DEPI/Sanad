namespace SANAD.Domain.Entities;

/// <summary>
/// Per-user, per-type email preference (FR-NOT-8). A missing row means the email channel is
/// enabled. In-app notifications are always kept; only email delivery can be opted out.
/// </summary>
public sealed class NotificationPreference
{
    public required string UserId { get; set; }
    public required string Type { get; set; }
    public bool EmailEnabled { get; set; }
    public DateTime UpdatedAt { get; set; }
}
