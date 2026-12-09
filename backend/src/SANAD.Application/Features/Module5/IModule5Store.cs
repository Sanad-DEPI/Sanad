using SANAD.Domain.Entities;

namespace SANAD.Application.Features.Module5;

public interface IModule5Store
{
    Task AddAuditLogAsync(AuditLog entry, CancellationToken ct);
    Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(AuditLogQuery query, CancellationToken ct);

    Task AddNotificationAsync(NotificationOutbox notification, CancellationToken ct);

    /// <summary>Recipient-scoped inbox query: the user filter is applied in SQL, not after loading.</summary>
    Task<IReadOnlyList<NotificationOutbox>> GetInboxAsync(string userId, NotificationInboxQuery query, CancellationToken ct);

    Task<int> CountUnreadNotificationsAsync(string userId, CancellationToken ct);

    /// <summary>Loads one notification that belongs to the user, tracked so read state can be saved.</summary>
    Task<NotificationOutbox?> GetNotificationAsync(Guid id, string userId, CancellationToken ct);

    Task<int> MarkAllNotificationsReadAsync(string userId, DateTime nowUtc, CancellationToken ct);

    /// <summary>
    /// Takes a short lease on the notifications that are due for delivery. Rows are stamped with
    /// LastAttemptAt, an incremented Attempts, and NextAttemptAt = now + lease before they are
    /// dispatched, so a second worker instance cannot dispatch the same notification.
    /// </summary>
    Task<IReadOnlyList<NotificationOutbox>> ClaimDueNotificationsAsync(
        DateTime nowUtc,
        int take,
        TimeSpan lease,
        CancellationToken ct);

    /// <summary>Preferences of one user only; the caller cannot request another user's rows.</summary>
    Task<IReadOnlyList<NotificationPreference>> GetNotificationPreferencesAsync(string userId, CancellationToken ct);

    /// <summary>Inserts or updates one preference row and saves it.</summary>
    Task UpsertNotificationPreferenceAsync(NotificationPreference preference, CancellationToken ct);

    /// <summary>True when no opt-out row exists for this user and type.</summary>
    Task<bool> IsEmailDeliveryEnabledAsync(string userId, string type, CancellationToken ct);

    Task AddReportAsync(Report report, CancellationToken ct);
    Task<Report?> GetReportByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Report>> GetReportsAsync(int take, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
