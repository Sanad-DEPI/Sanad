using Microsoft.EntityFrameworkCore;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Persistence;

namespace SANAD.Infrastructure.Persistence.Repositories;

public sealed class Module5Store(AppDbContext db) : IModule5Store
{
    public Task AddAuditLogAsync(AuditLog entry, CancellationToken ct) { db.Set<AuditLog>().Add(entry); return Task.CompletedTask; }
    public async Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(string? entityName, string? entityId, int take, CancellationToken ct)
    {
        var q = db.Set<AuditLog>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(entityName)) q = q.Where(x => x.EntityName == entityName.Trim());
        if (!string.IsNullOrWhiteSpace(entityId)) q = q.Where(x => x.EntityId == entityId.Trim());
        return await q.OrderByDescending(x => x.At).Take(take).ToListAsync(ct);
    }
    public Task AddNotificationAsync(NotificationOutbox notification, CancellationToken ct) { db.Set<NotificationOutbox>().Add(notification); return Task.CompletedTask; }
    public async Task<IReadOnlyList<NotificationOutbox>> GetNotificationsAsync(string? status, int take, CancellationToken ct)
    {
        var q = db.Set<NotificationOutbox>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(x => x.Status == status);
        return await q.OrderByDescending(x => x.CreatedAt).Take(take).ToListAsync(ct);
    }
    public Task AddReportAsync(Report report, CancellationToken ct) { db.Set<Report>().Add(report); return Task.CompletedTask; }
    public Task<Report?> GetReportByIdAsync(Guid id, CancellationToken ct) => db.Set<Report>().FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IReadOnlyList<Report>> GetReportsAsync(int take, CancellationToken ct) => await db.Set<Report>().AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(take).ToListAsync(ct);
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
