using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;

namespace SANAD.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Records the money of a confirmed donation in the ledger, in the same save that marks the
/// donation as Succeeded, so the two succeed or fail together. A Donation entry carries the full
/// amount and a separate Fee entry carries the operating fee, so the available balance is the
/// amount minus the fee. Payments (including the development simulation) need no ledger code.
/// </summary>
public sealed class DonationLedgerInterceptor : SaveChangesInterceptor
{
    public static readonly DonationLedgerInterceptor Instance = new();

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Record(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Record(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Record(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var confirmed = context.ChangeTracker.Entries<Donation>()
            .Where(IsNewlySucceeded)
            .Select(entry => entry.Entity)
            .ToList();

        foreach (var donation in confirmed)
        {
            var now = donation.ConfirmedAt ?? DateTime.UtcNow;

            context.Set<LedgerEntry>().Add(LedgerEntry.Create(
                LedgerEntryType.Donation, donation.Amount, donation.Id, null, null, now));

            if (donation.FeeAmount > 0)
            {
                context.Set<LedgerEntry>().Add(LedgerEntry.Create(
                    LedgerEntryType.Fee, donation.FeeAmount, donation.Id, null, null, now));
            }
        }
    }

    private static bool IsNewlySucceeded(EntityEntry<Donation> entry)
    {
        var status = entry.Property(donation => donation.Status);

        return entry.State switch
        {
            EntityState.Added => status.CurrentValue == DonationStatus.Succeeded,
            EntityState.Modified => status.OriginalValue is DonationStatus.Pending or DonationStatus.Failed &&
                                    status.CurrentValue == DonationStatus.Succeeded,
            _ => false
        };
    }
}
