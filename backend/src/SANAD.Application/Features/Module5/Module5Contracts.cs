using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Module5;

public sealed record NotificationOutboxDto(Guid Id, string UserId, string Type, string Channel,
    string Subject, string Body, string Status, int Attempts, DateTime CreatedAt, DateTime? SentAt,
    Guid? DonationId, Guid? PayoutId, Guid? CaseId, Guid? SpecificNeedId);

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

public interface INotificationOutboxService
{
    Task<NotificationOutboxDto> EnqueueAsync(EnqueueNotificationRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationOutboxDto>> GetRecentAsync(string? status, int take = 50, CancellationToken ct = default);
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
    Task<IReadOnlyList<AuditLogDto>> QueryAsync(string? entityName, string? entityId, int take = 50, CancellationToken ct = default);
}
