using SANAD.Domain.Constants;
using SANAD.Domain.Entities;

namespace SANAD.Application.Features.Module5;

public sealed class NotificationOutboxService(IModule5Store store, TimeProvider clock) : INotificationOutboxService
{
    public async Task<NotificationOutboxDto> EnqueueAsync(EnqueueNotificationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.UserId)) throw new ArgumentException("UserId is required.", nameof(request));
        if (!NotificationType.All.Contains(request.Type, StringComparer.Ordinal)) throw new ArgumentException("Unsupported notification Type.", nameof(request));
        if (!NotificationChannel.All.Contains(request.Channel, StringComparer.Ordinal)) throw new ArgumentException("Unsupported notification Channel.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Body)) throw new ArgumentException("Subject and Body are required.", nameof(request));

        MaxLength.Check(request.UserId, 450, nameof(request.UserId));
        MaxLength.Check(request.Subject, 250, nameof(request.Subject));
        MaxLength.Check(request.Body, 4000, nameof(request.Body));

        var item = new NotificationOutbox
        {
            Id = Guid.NewGuid(), UserId = request.UserId.Trim(), Type = request.Type, Channel = request.Channel,
            Subject = request.Subject.Trim(), Body = request.Body.Trim(), DonationId = request.DonationId,
            PayoutId = request.PayoutId, CaseId = request.CaseId, SpecificNeedId = request.SpecificNeedId,
            Status = NotificationStatus.Queued, Attempts = 0, CreatedAt = clock.GetUtcNow().UtcDateTime, SentAt = null
        };
        if (!item.HasValidReferencesForType()) throw new ArgumentException("Business references do not match the notification Type.", nameof(request));
        await store.AddNotificationAsync(item, ct);
        await store.SaveChangesAsync(ct);
        return Map(item);
    }

    public async Task<IReadOnlyList<NotificationOutboxDto>> GetRecentAsync(string? status, int take = 50, CancellationToken ct = default)
    {
        if (status is not null && !NotificationStatus.All.Contains(status, StringComparer.Ordinal)) throw new ArgumentException("Unsupported notification status.", nameof(status));
        var rows = await store.GetNotificationsAsync(status, Math.Clamp(take, 1, 200), ct);
        return rows.Select(Map).ToArray();
    }

    private static NotificationOutboxDto Map(NotificationOutbox x) => new(x.Id, x.UserId, x.Type, x.Channel, x.Subject, x.Body, x.Status, x.Attempts, x.CreatedAt, x.SentAt, x.DonationId, x.PayoutId, x.CaseId, x.SpecificNeedId);
}

public sealed class ReportService(IModule5Store store, TimeProvider clock) : IReportService
{
    public async Task<ReportDto> RegisterGeneratedReportAsync(string generatedById, CreateReportRecordRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(generatedById)) throw new ArgumentException("GeneratedById is required.", nameof(generatedById));
        if (string.IsNullOrWhiteSpace(request.ReportType) || string.IsNullOrWhiteSpace(request.FilePath) || string.IsNullOrWhiteSpace(request.FileHash)) throw new ArgumentException("Report metadata is required.", nameof(request));
        if (!SupportedReportTypes.Contains(request.ReportType.Trim())) throw new ArgumentException("Unsupported report type.", nameof(request));
        if (!IsValidHexHash(request.FileHash.Trim())) throw new ArgumentException("Invalid report file hash format.", nameof(request));
        if (request.PeriodEnd < request.PeriodStart) throw new ArgumentException("PeriodEnd cannot precede PeriodStart.", nameof(request));
        MaxLength.Check(generatedById, 450, nameof(generatedById));
        MaxLength.Check(request.ReportType, 100, nameof(request.ReportType));
        MaxLength.Check(request.FilePath, 500, nameof(request.FilePath));
        MaxLength.Check(request.FileHash, 128, nameof(request.FileHash));
        var row = new Report { Id = Guid.NewGuid(), GeneratedById = generatedById.Trim(), ReportType = request.ReportType.Trim(), PeriodStart = request.PeriodStart, PeriodEnd = request.PeriodEnd, FilePath = request.FilePath.Trim(), FileHash = request.FileHash.Trim(), CreatedAt = clock.GetUtcNow().UtcDateTime, IsDeleted = false };
        await store.AddReportAsync(row, ct);
        await store.SaveChangesAsync(ct);
        return Map(row);
    }

    public async Task<IReadOnlyList<ReportDto>> GetActiveAsync(int take = 50, CancellationToken ct = default) =>
        (await store.GetReportsAsync(Math.Clamp(take, 1, 200), ct)).Select(Map).ToArray();

    public async Task<bool> SoftDeleteAsync(Guid reportId, string? deletedById, CancellationToken ct = default)
    {
        var row = await store.GetReportByIdAsync(reportId, ct);
        if (row is null || row.IsDeleted) return false;
        row.IsDeleted = true; row.DeletedAt = clock.GetUtcNow().UtcDateTime;
        row.DeletedById = string.IsNullOrWhiteSpace(deletedById) ? null : deletedById.Trim();
        if (!row.HasValidSoftDeleteState()) throw new InvalidOperationException("Invalid report soft-delete state.");
        await store.SaveChangesAsync(ct);
        return true;
    }

    private static readonly HashSet<string> SupportedReportTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AuditSummary",
        "NotificationDeliverySummary",
        "OperationalSummary"
    };

    private static bool IsValidHexHash(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash) || hash.Length is < 32 or > 128)
            return false;

        return Uri.TryCreate("https://example.test/" + hash, UriKind.Absolute, out _)
            && hash.All(Uri.IsHexDigit);
    }

    private static ReportDto Map(Report x) => new(x.Id, x.GeneratedById, x.ReportType, x.PeriodStart, x.PeriodEnd, x.FilePath, x.FileHash, x.CreatedAt, x.IsDeleted, x.DeletedAt, x.DeletedById);
}

public sealed class AuditLogService(IModule5Store store, TimeProvider clock) : IAuditLogService
{
    public async Task<AuditLogDto> AppendAsync(RecordAuditEntryCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.Action) || string.IsNullOrWhiteSpace(command.EntityName) || string.IsNullOrWhiteSpace(command.EntityId))
            throw new ArgumentException("Action, EntityName and EntityId are required.", nameof(command));
        MaxLength.Check(command.UserId, 450, nameof(command.UserId));
        MaxLength.Check(command.Action, 100, nameof(command.Action));
        MaxLength.Check(command.EntityName, 100, nameof(command.EntityName));
        MaxLength.Check(command.EntityId, 450, nameof(command.EntityId));
        MaxLength.Check(command.OldValue, 4000, nameof(command.OldValue));
        MaxLength.Check(command.NewValue, 4000, nameof(command.NewValue));
        var row = new AuditLog { Id = Guid.NewGuid(), UserId = string.IsNullOrWhiteSpace(command.UserId) ? null : command.UserId.Trim(), Action = command.Action.Trim(), EntityName = command.EntityName.Trim(), EntityId = command.EntityId.Trim(), OldValue = command.OldValue, NewValue = command.NewValue, At = clock.GetUtcNow().UtcDateTime };
        await store.AddAuditLogAsync(row, ct);
        await store.SaveChangesAsync(ct);
        return Map(row);
    }

    public async Task<IReadOnlyList<AuditLogDto>> QueryAsync(string? entityName, string? entityId, int take = 50, CancellationToken ct = default) =>
        (await store.GetAuditLogsAsync(entityName, entityId, Math.Clamp(take, 1, 200), ct)).Select(Map).ToArray();

    private static AuditLogDto Map(AuditLog x) => new(x.Id, x.UserId, x.Action, x.EntityName, x.EntityId, x.OldValue, x.NewValue, x.At);
}

/// <summary>Mirrors the column lengths so over-long input fails before reaching SQL Server.</summary>
internal static class MaxLength
{
    public static void Check(string? value, int max, string name)
    {
        if (value is not null && value.Length > max)
            throw new ArgumentException($"{name} exceeds {max} characters.", name);
    }
}


