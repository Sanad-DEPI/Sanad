namespace SANAD.Domain.Constants;

public static class NotificationType
{
    public const string DonationImpact = "DonationImpact";
    public const string PayoutImpact = "PayoutImpact";
    public const string CaseStatus = "CaseStatus";
    public const string SpecificNeedCovered = "SpecificNeedCovered";
    public const string MonthlyReminder = "MonthlyReminder";
    public static readonly string[] All = [DonationImpact, PayoutImpact, CaseStatus, SpecificNeedCovered, MonthlyReminder];
}

public static class NotificationChannel
{
    public const string Email = "Email";
    public const string Sms = "SMS";

    /// <summary>Inbox-only copy. It is never sent to an external provider.</summary>
    public const string InApp = "InApp";
    public static readonly string[] All = [Email, Sms, InApp];
}

public static class NotificationStatus
{
    public const string Queued = "Queued";
    public const string Sent = "Sent";
    public const string Failed = "Failed";
    public static readonly string[] All = [Queued, Sent, Failed];
}
