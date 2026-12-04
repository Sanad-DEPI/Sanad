using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Services;

/// <summary>Prevents application code from changing or deleting persisted audit rows.</summary>
public sealed class AuditLogAppendOnlyInterceptor : SaveChangesInterceptor
{
    private static void Validate(DbContext? context)
    {
        if (context is null) return;
        var invalid = context.ChangeTracker.Entries<AuditLog>()
            .FirstOrDefault(e => e.State is EntityState.Modified or EntityState.Deleted);
        if (invalid is not null)
            throw new InvalidOperationException("AuditLog records are append-only and cannot be updated or deleted.");
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    { Validate(eventData.Context); return base.SavingChanges(eventData, result); }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    { Validate(eventData.Context); return base.SavingChangesAsync(eventData, result, cancellationToken); }
}
