using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Module5;

/// <summary>
/// A notification as the recipient sees it. Delivery diagnostics are included so the Manager can
/// see why a notification failed without reading the notification body in logs.
/// </summary>
public sealed record NotificationOutboxDto(
    Guid Id,
    string UserId,
    string Type,
    string Channel,
    string Subject,
    string Body,
    string Status,
    int Attempts,
    DateTime CreatedAt,
    DateTime? SentAt,
    DateTime? ReadAt,
    string? FailureReason,
    DateTime? LastAttemptAt,
    DateTime? NextAttemptAt,
    Guid? DonationId,
    Guid? PayoutId,
    Guid? CaseId,
    Guid? SpecificNeedId)
{
    public bool IsRead => ReadAt.HasValue;
}

public sealed class EnqueueNotificationRequest
{
    [Required, MaxLength(450)] public string UserId { get; set; } = string.Empty;
    [Required, MaxLength(50)] public string Type { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string Channel { get; set; } = string.Empty;
    [Required, MaxLength(250)] public string Subject { get; set; } = string.Empty;
    [Required, MaxLength(4000)] public string Body { get; set; } = string.Empty;
    public Guid? DonationId { get; set; }
    public Guid? PayoutId { get; set; }
    public Guid? CaseId { get; set; }
    public Guid? SpecificNeedId { get; set; }
}

/// <summary>
/// Recipient-scoped inbox filter. Every read is constrained to the authenticated user's ID,
/// so older notifications are never lost by fetching globally and filtering afterwards.
/// </summary>
public sealed record NotificationInboxQuery(
    string? Status = null,
    bool UnreadOnly = false,
    int Take = 50,
    int Skip = 0);

public sealed record ReportDto(Guid Id, string GeneratedById, string ReportType, DateOnly PeriodStart,
    DateOnly PeriodEnd, string FilePath, string FileHash, DateTime CreatedAt, bool IsDeleted,
    DateTime? DeletedAt, string? DeletedById);

public sealed class CreateReportRecordRequest
{
    [Required, MaxLength(100)] public string ReportType { get; set; } = string.Empty;
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    [Required, MaxLength(500)] public string FilePath { get; set; } = string.Empty;
    [Required, MaxLength(128)] public string FileHash { get; set; } = string.Empty;
}

public sealed record AuditLogDto(Guid Id, string? UserId, string Action, string EntityName,
    string EntityId, string? OldValue, string? NewValue, DateTime At);

public sealed record RecordAuditEntryCommand(string? UserId, string Action, string EntityName,
    string EntityId, string? OldValue, string? NewValue, DateTime? AtUtc = null);

/// <summary>Read filter for the audit log. All fields are optional.</summary>
public sealed record AuditLogQuery(
    string? EntityName = null,
    string? EntityId = null,
    string? Action = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int Take = 50,
    int Skip = 0);

public interface INotificationOutboxService
{
    Task<NotificationOutboxDto> EnqueueAsync(EnqueueNotificationRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<NotificationOutboxDto>> GetInboxAsync(
        string userId,
        NotificationInboxQuery query,
        CancellationToken ct = default);

    Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default);

    /// <summary>Marks one notification read. Returns false when it does not belong to the user.</summary>
    Task<bool> MarkReadAsync(string userId, Guid notificationId, CancellationToken ct = default);

    /// <summary>Marks every unread notification of the user read. Returns the number changed.</summary>
    Task<int> MarkAllReadAsync(string userId, CancellationToken ct = default);
}

public interface IReportService
{
    Task<ReportDto> RegisterGeneratedReportAsync(string generatedById, CreateReportRecordRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ReportDto>> GetActiveAsync(int take = 50, CancellationToken ct = default);
    Task<bool> SoftDeleteAsync(Guid reportId, string? deletedById, CancellationToken ct = default);
}

public interface IAuditLogService
{
    Task<AuditLogDto> AppendAsync(RecordAuditEntryCommand command, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLogDto>> QueryAsync(AuditLogQuery query, CancellationToken ct = default);
}
