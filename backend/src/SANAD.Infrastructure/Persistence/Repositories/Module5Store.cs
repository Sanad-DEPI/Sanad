using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Repositories;

public sealed class Module5Store(AppDbContext db) : IModule5Store
{
    public Task AddAuditLogAsync(AuditLog entry, CancellationToken ct)
    {
        db.Set<AuditLog>().Add(entry);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(AuditLogQuery query, CancellationToken ct)
    {
        var rows = db.Set<AuditLog>().AsNoTracking();

        if (query.EntityName is not null)
        {
            rows = rows.Where(x => x.EntityName == query.EntityName);
        }

        if (query.EntityId is not null)
        {
            rows = rows.Where(x => x.EntityId == query.EntityId);
        }

        if (query.Action is not null)
        {
            rows = rows.Where(x => x.Action == query.Action);
        }

        if (query.FromUtc.HasValue)
        {
            rows = rows.Where(x => x.At >= query.FromUtc.Value);
        }

        if (query.ToUtc.HasValue)
        {
            rows = rows.Where(x => x.At <= query.ToUtc.Value);
        }

        return await rows
            .OrderByDescending(x => x.At)
            .Skip(query.Skip)
            .Take(query.Take)
            .ToListAsync(ct);
    }

    public Task AddNotificationAsync(NotificationOutbox notification, CancellationToken ct)
    {
        db.Set<NotificationOutbox>().Add(notification);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<NotificationOutbox>> GetInboxAsync(
        string userId,
        NotificationInboxQuery query,
        CancellationToken ct)
    {
        // The recipient filter is part of the SQL query, so paging is correct and older
        // notifications are never dropped by filtering a global page in memory.
        var rows = db.Set<NotificationOutbox>()
            .AsNoTracking()
            .Where(x => x.UserId == userId);

        if (query.Status is not null)
        {
            rows = rows.Where(x => x.Status == query.Status);
        }

        if (query.UnreadOnly)
        {
            rows = rows.Where(x => x.ReadAt == null);
        }

        return await rows
            .OrderByDescending(x => x.CreatedAt)
            .Skip(query.Skip)
            .Take(query.Take)
            .ToListAsync(ct);
    }

    public Task<int> CountUnreadNotificationsAsync(string userId, CancellationToken ct) =>
        db.Set<NotificationOutbox>().CountAsync(x => x.UserId == userId && x.ReadAt == null, ct);

    public Task<NotificationOutbox?> GetNotificationAsync(Guid id, string userId, CancellationToken ct) =>
        db.Set<NotificationOutbox>().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<int> MarkAllNotificationsReadAsync(string userId, DateTime nowUtc, CancellationToken ct)
    {
        var unread = await db.Set<NotificationOutbox>()
            .Where(x => x.UserId == userId && x.ReadAt == null)
            .ToListAsync(ct);

        foreach (var item in unread)
        {
            item.ReadAt = nowUtc;
        }

        return unread.Count;
    }

    public async Task<IReadOnlyList<NotificationOutbox>> ClaimDueNotificationsAsync(
        DateTime nowUtc,
        int take,
        TimeSpan lease,
        CancellationToken ct)
    {
        IDbContextTransaction? transaction = null;
        if (db.Database.IsRelational())
        {
            transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        }

        try
        {
            var due = await db.Set<NotificationOutbox>()
                .Where(x => x.Status == NotificationStatus.Queued &&
                            (x.NextAttemptAt == null || x.NextAttemptAt <= nowUtc))
                .OrderBy(x => x.CreatedAt)
                .Take(take)
                .ToListAsync(ct);

            var leaseUntil = nowUtc.Add(lease);
            foreach (var item in due)
            {
                // The attempt is counted before dispatch and the row is leased, so a second
                // worker cannot dispatch the same notification and a crash still counts as an attempt.
                item.Attempts += 1;
                item.LastAttemptAt = nowUtc;
                item.NextAttemptAt = leaseUntil;
            }

            if (due.Count > 0)
            {
                await db.SaveChangesAsync(ct);
            }

            if (transaction is not null)
            {
                await transaction.CommitAsync(ct);
            }

            return due;
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(ct);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<IReadOnlyList<NotificationPreference>> GetNotificationPreferencesAsync(
        string userId,
        CancellationToken ct) =>
        await db.NotificationPreferences
            .AsNoTracking()
            .Where(preference => preference.UserId == userId)
            .ToListAsync(ct);

    public async Task UpsertNotificationPreferenceAsync(NotificationPreference preference, CancellationToken ct)
    {
        var existing = await db.NotificationPreferences.FirstOrDefaultAsync(
            row => row.UserId == preference.UserId && row.Type == preference.Type,
            ct);

        if (existing is null)
        {
            db.NotificationPreferences.Add(preference);
        }
        else
        {
            existing.EmailEnabled = preference.EmailEnabled;
            existing.UpdatedAt = preference.UpdatedAt;
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> IsEmailDeliveryEnabledAsync(string userId, string type, CancellationToken ct) =>
        !await db.NotificationPreferences.AnyAsync(
            preference => preference.UserId == userId &&
                          preference.Type == type &&
                          !preference.EmailEnabled,
            ct);

    public Task AddReportAsync(Report report, CancellationToken ct)
    {
        db.Set<Report>().Add(report);
        return Task.CompletedTask;
    }

    public Task<Report?> GetReportByIdAsync(Guid id, CancellationToken ct) =>
        db.Set<Report>().IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Report>> GetReportsAsync(int take, CancellationToken ct) =>
        await db.Set<Report>().AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(take).ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
