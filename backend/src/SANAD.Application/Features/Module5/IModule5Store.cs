using SANAD.Domain.Entities;

namespace SANAD.Application.Features.Module5;

public interface IModule5Store
{
    Task AddAuditLogAsync(AuditLog entry, CancellationToken ct);
    Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(string? entityName, string? entityId, int take, CancellationToken ct);
    Task AddNotificationAsync(NotificationOutbox notification, CancellationToken ct);
    Task<IReadOnlyList<NotificationOutbox>> GetNotificationsAsync(string? status, int take, CancellationToken ct);
    Task AddReportAsync(Report report, CancellationToken ct);
    Task<Report?> GetReportByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Report>> GetReportsAsync(int take, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
