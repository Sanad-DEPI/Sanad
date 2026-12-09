using SANAD.Domain.Models;
using SANAD.Domain.Entities;

namespace SANAD.Application.Features.Donations;

public interface IDonationStore
{
    Task<IReadOnlyList<DonationCategory>> ListCategoriesAsync(CancellationToken cancellationToken = default);

    Task<DonationCategory?> GetCategoryAsync(Guid? id, CancellationToken cancellationToken = default);

    Task<Donor?> GetDonorByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<Donation?> GetDonationAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PaymentTransaction?> GetTransactionByGatewayRefAsync(string gatewayRef, CancellationToken cancellationToken = default);

    Task<PaymentTransaction?> GetTransactionByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Donation>> ListDonationsByDonorAsync(Guid donorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Donation>> ListDonationsAsync(int skip, int take, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Donation>> ListPendingCreatedBeforeAsync(DateTime cutoff, CancellationToken cancellationToken = default);

    void AddDonor(Donor donor);

    void AddDonation(Donation donation);

    void AddTransaction(PaymentTransaction transaction);

    void AddLedgerEntry(LedgerEntry entry);

    void AddRefundResolution(DonationRefundResolution resolution);

    Task<bool> HasRefundLedgerEntryAsync(Guid donationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records a verified webhook event. Returns false when the same event was already recorded
    /// (the database unique index decides, so concurrent duplicates are rejected too).
    /// </summary>
    Task<bool> TryRecordWebhookEventAsync(PaymentWebhookEvent webhookEvent, CancellationToken cancellationToken = default);

    /// <summary>Runs the work in one serializable transaction, or just runs it where there are none.</summary>
    Task<T> InSerializableTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
