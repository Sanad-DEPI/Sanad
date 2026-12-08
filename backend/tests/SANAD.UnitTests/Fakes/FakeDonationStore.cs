using SANAD.Application.Features.Donations;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;

namespace SANAD.UnitTests.Fakes;

public sealed class FakeDonationStore : IDonationStore
{
    public List<DonationCategory> Categories { get; } = [];
    public List<Donor> Donors { get; } = [];
    public List<Donation> Donations { get; } = [];
    public List<PaymentTransaction> Transactions { get; } = [];
    public List<LedgerEntry> LedgerEntries { get; } = [];
    public List<DonationRefundResolution> RefundResolutions { get; } = [];
    public int SaveCount { get; private set; }

    public Task<IReadOnlyList<DonationCategory>> ListCategoriesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DonationCategory>>(Categories.ToList());

    public Task<DonationCategory?> GetCategoryAsync(Guid? id, CancellationToken cancellationToken = default) =>
        Task.FromResult(id is null ? null : Categories.FirstOrDefault(category => category.Id == id.Value));

    public Task<Donor?> GetDonorByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Donors.FirstOrDefault(donor => donor.UserId == userId));

    public Task<Donation?> GetDonationAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Donations.FirstOrDefault(donation => donation.Id == id));

    public Task<PaymentTransaction?> GetTransactionByGatewayRefAsync(string gatewayRef, CancellationToken cancellationToken = default) =>
        Task.FromResult(Transactions.FirstOrDefault(transaction => transaction.GatewayRef == gatewayRef));

    public Task<PaymentTransaction?> GetTransactionByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Transactions.FirstOrDefault(transaction => transaction.DonationId == donationId));

    public Task<IReadOnlyList<Donation>> ListDonationsByDonorAsync(Guid donorId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Donation>>(Donations.Where(donation => donation.DonorId == donorId).ToList());

    public Task<IReadOnlyList<Donation>> ListDonationsAsync(int skip, int take, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Donation>>(Donations.OrderByDescending(donation => donation.CreatedAt).Skip(skip).Take(take).ToList());

    public Task<IReadOnlyList<Donation>> ListPendingCreatedBeforeAsync(DateTime cutoff, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Donation>>(
            Donations.Where(donation => donation.Status == DonationStatus.Pending && donation.CreatedAt < cutoff).ToList());

    public void AddDonor(Donor donor) => Donors.Add(donor);

    public void AddDonation(Donation donation) => Donations.Add(donation);

    public void AddTransaction(PaymentTransaction transaction) => Transactions.Add(transaction);

    public void AddLedgerEntry(LedgerEntry entry) => LedgerEntries.Add(entry);

    public void AddRefundResolution(DonationRefundResolution resolution) => RefundResolutions.Add(resolution);

    public Task<bool> HasRefundLedgerEntryAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(LedgerEntries.Any(entry =>
            entry.DonationId == donationId && entry.EntryType == LedgerEntryType.Refund));

    public List<PaymentWebhookEvent> WebhookEvents { get; } = [];

    public Task<bool> TryRecordWebhookEventAsync(
        PaymentWebhookEvent webhookEvent,
        CancellationToken cancellationToken = default)
    {
        // Mirrors the database unique index on (Gateway, GatewayRef, PayloadHash).
        var duplicate = WebhookEvents.Any(item =>
            item.Gateway == webhookEvent.Gateway &&
            item.GatewayRef == webhookEvent.GatewayRef &&
            item.PayloadHash == webhookEvent.PayloadHash);

        if (duplicate)
        {
            return Task.FromResult(false);
        }

        WebhookEvents.Add(webhookEvent);
        SaveCount++;
        return Task.FromResult(true);
    }

    public Task<T> InSerializableTransactionAsync<T>(
        Func<Task<T>> work,
        CancellationToken cancellationToken = default) => work();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
