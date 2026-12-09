namespace SANAD.Application.Features.Donations;

public sealed class DonationExpiryService(IDonationStore store, DonationSettings settings, TimeProvider time) : IDonationExpiryService
{
    public async Task<int> ExpirePendingAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = time.GetUtcNow().UtcDateTime.AddMinutes(-settings.ExpiryMinutes);
        var pending = await store.ListPendingCreatedBeforeAsync(cutoff, cancellationToken);

        foreach (var donation in pending)
        {
            donation.MarkFailed();
        }

        if (pending.Count > 0)
        {
            await store.SaveChangesAsync(cancellationToken);
        }

        return pending.Count;
    }
}
