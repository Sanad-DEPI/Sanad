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

        var now = clock.GetUtcNow().UtcDateTime;
        var item = new NotificationOutbox
        {
            Id = Guid.NewGuid(), UserId = request.UserId.Trim(), Type = request.Type, Channel = request.Channel,
            Subject = request.Subject.Trim(), Body = request.Body.Trim(), DonationId = request.DonationId,
            PayoutId = request.PayoutId, CaseId = request.CaseId, SpecificNeedId = request.SpecificNeedId,
            Status = NotificationStatus.Queued, Attempts = 0, CreatedAt = now, SentAt = null,
            // Due immediately; retries move it forward instead of blocking the first attempt.
            NextAttemptAt = now
        };
        if (!item.HasValidReferencesForType()) throw new ArgumentException("Business references do not match the notification Type.", nameof(request));
        await store.AddNotificationAsync(item, ct);
        await store.SaveChangesAsync(ct);
        return Map(item);
    }

    public async Task<IReadOnlyList<NotificationOutboxDto>> GetInboxAsync(
        string userId,
        NotificationInboxQuery query,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var recipient = RequireUserId(userId);
        if (query.Status is not null && !NotificationStatus.All.Contains(query.Status, StringComparer.Ordinal))
            throw new ArgumentException("Unsupported notification status.", nameof(query));

        var rows = await store.GetInboxAsync(recipient, Normalize(query), ct);
        return rows.Select(Map).ToArray();
    }

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default) =>
        store.CountUnreadNotificationsAsync(RequireUserId(userId), ct);

    public async Task<bool> MarkReadAsync(string userId, Guid notificationId, CancellationToken ct = default)
    {
        var recipient = RequireUserId(userId);
        if (notificationId == Guid.Empty) throw new ArgumentException("A notification id is required.", nameof(notificationId));

        var item = await store.GetNotificationAsync(notificationId, recipient, ct);
        if (item is null)
        {
            // Not found and not-owned are reported the same way, so ownership cannot be probed.
            return false;
        }

        if (item.ReadAt is null)
        {
            item.ReadAt = clock.GetUtcNow().UtcDateTime;
            await store.SaveChangesAsync(ct);
        }

        return true;
    }

    public async Task<int> MarkAllReadAsync(string userId, CancellationToken ct = default)
    {
        var recipient = RequireUserId(userId);
        var changed = await store.MarkAllNotificationsReadAsync(
            recipient,
            clock.GetUtcNow().UtcDateTime,
            ct);

        if (changed > 0)
        {
            await store.SaveChangesAsync(ct);
        }

        return changed;
    }

    private static string RequireUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("A recipient user id is required.", nameof(userId));
        MaxLength.Check(userId, 450, nameof(userId));
        return userId.Trim();
    }

    private static NotificationInboxQuery Normalize(NotificationInboxQuery query) =>
        query with { Take = Math.Clamp(query.Take, 1, 100), Skip = Math.Max(0, query.Skip) };

    private static NotificationOutboxDto Map(NotificationOutbox x) => new(
        x.Id, x.UserId, x.Type, x.Channel, x.Subject, x.Body, x.Status, x.Attempts, x.CreatedAt, x.SentAt,
        x.ReadAt, x.FailureReason, x.LastAttemptAt, x.NextAttemptAt,
        x.DonationId, x.PayoutId, x.CaseId, x.SpecificNeedId);
}

public sealed class NotificationPreferenceService(IModule5Store store, TimeProvider clock)
    : INotificationPreferenceService
{
    public async Task<IReadOnlyList<NotificationPreferenceDto>> GetAsync(string userId, CancellationToken ct = default)
    {
        var recipient = RequireUserId(userId);
        var rows = await store.GetNotificationPreferencesAsync(recipient, ct);
        var byType = rows.ToDictionary(row => row.Type, row => row.EmailEnabled, StringComparer.Ordinal);

        return NotificationType.All
            .Select(type => new NotificationPreferenceDto(type, byType.GetValueOrDefault(type, true)))
            .ToArray();
    }

    public async Task<IReadOnlyList<NotificationPreferenceDto>> UpdateAsync(
        string userId,
        UpdateNotificationPreferencesRequest request,
        CancellationToken ct = default)
    {
        var recipient = RequireUserId(userId);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Preferences is null || request.Preferences.Count == 0)
            throw new ArgumentException("At least one preference is required.", nameof(request));

        var items = request.Preferences
            .Select(item => new
            {
                Type = item.Type?.Trim() ?? string.Empty,
                item.EmailEnabled
            })
            .ToArray();

        if (items.Any(item => !NotificationType.All.Contains(item.Type, StringComparer.Ordinal)))
            throw new ArgumentException("Unsupported notification Type.", nameof(request));
        if (items.Select(item => item.Type).Distinct(StringComparer.Ordinal).Count() != items.Length)
            throw new ArgumentException("A notification Type may appear only once.", nameof(request));

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var item in items)
        {
            await store.UpsertNotificationPreferenceAsync(new NotificationPreference
            {
                UserId = recipient,
                Type = item.Type,
                EmailEnabled = item.EmailEnabled,
                UpdatedAt = now
            }, ct);
        }

        return await GetAsync(recipient, ct);
    }

    private static string RequireUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("A user id is required.", nameof(userId));
        MaxLength.Check(userId, 450, nameof(userId));
        return userId.Trim();
    }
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

    public async Task<IReadOnlyList<AuditLogDto>> QueryAsync(AuditLogQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var normalized = query with
        {
            EntityName = NullIfBlank(query.EntityName),
            EntityId = NullIfBlank(query.EntityId),
            Action = NullIfBlank(query.Action),
            Take = Math.Clamp(query.Take, 1, 200),
            Skip = Math.Max(0, query.Skip)
        };

        if (normalized.FromUtc.HasValue && normalized.ToUtc.HasValue && normalized.ToUtc < normalized.FromUtc)
            throw new ArgumentException("The end of the range cannot precede its start.", nameof(query));

        return (await store.GetAuditLogsAsync(normalized, ct)).Select(Map).ToArray();
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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
