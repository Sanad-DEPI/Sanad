using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SANAD.Application.Features.Donations;
using SANAD.Domain.Enums;
using SANAD.Domain.Entities;
using SANAD.Domain.Exceptions;
using SANAD.Domain.Models;

namespace SANAD.Infrastructure.Persistence.Repositories;

public sealed class DonationStore(AppDbContext db) : IDonationStore
{
    public async Task<IReadOnlyList<DonationCategory>> ListCategoriesAsync(CancellationToken cancellationToken = default) =>
        await db.DonationCategories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);

    public Task<DonationCategory?> GetCategoryAsync(Guid? id, CancellationToken cancellationToken = default) =>
        id is null
            ? Task.FromResult<DonationCategory?>(null)
            : db.DonationCategories.FirstOrDefaultAsync(category => category.Id == id.Value, cancellationToken);

    public Task<Donor?> GetDonorByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        db.Donors.FirstOrDefaultAsync(donor => donor.UserId == userId, cancellationToken);

    public Task<Donation?> GetDonationAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Donations.FirstOrDefaultAsync(donation => donation.Id == id, cancellationToken);

    public Task<PaymentTransaction?> GetTransactionByGatewayRefAsync(string gatewayRef, CancellationToken cancellationToken = default) =>
        db.PaymentTransactions.FirstOrDefaultAsync(transaction => transaction.GatewayRef == gatewayRef, cancellationToken);

    public Task<PaymentTransaction?> GetTransactionByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        db.PaymentTransactions.FirstOrDefaultAsync(transaction => transaction.DonationId == donationId, cancellationToken);

    public async Task<IReadOnlyList<Donation>> ListDonationsByDonorAsync(Guid donorId, CancellationToken cancellationToken = default) =>
        await db.Donations
            .AsNoTracking()
            .Where(donation => donation.DonorId == donorId)
            .OrderByDescending(donation => donation.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Donation>> ListDonationsAsync(int skip, int take, CancellationToken cancellationToken = default) =>
        await db.Donations
            .AsNoTracking()
            .OrderByDescending(donation => donation.CreatedAt)
            .ThenBy(donation => donation.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Donation>> ListPendingCreatedBeforeAsync(DateTime cutoff, CancellationToken cancellationToken = default) =>
        await db.Donations
            .Where(donation => donation.Status == DonationStatus.Pending && donation.CreatedAt < cutoff)
            .ToListAsync(cancellationToken);

    public void AddDonor(Donor donor) => db.Donors.Add(donor);

    public void AddDonation(Donation donation) => db.Donations.Add(donation);

    public void AddTransaction(PaymentTransaction transaction) => db.PaymentTransactions.Add(transaction);

    public void AddLedgerEntry(LedgerEntry entry) => db.LedgerEntries.Add(entry);

    public void AddRefundResolution(DonationRefundResolution resolution) =>
        db.DonationRefundResolutions.Add(resolution);

    public Task<bool> HasRefundLedgerEntryAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        db.LedgerEntries.AnyAsync(
            entry => entry.DonationId == donationId && entry.EntryType == LedgerEntryType.Refund,
            cancellationToken);

    public async Task<bool> TryRecordWebhookEventAsync(
        PaymentWebhookEvent webhookEvent,
        CancellationToken cancellationToken = default)
    {
        var exists = await db.PaymentWebhookEvents.AnyAsync(
            item => item.Gateway == webhookEvent.Gateway &&
                    item.GatewayRef == webhookEvent.GatewayRef &&
                    item.PayloadHash == webhookEvent.PayloadHash,
            cancellationToken);

        if (exists)
        {
            return false;
        }

        db.PaymentWebhookEvents.Add(webhookEvent);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
        {
            db.Entry(webhookEvent).State = EntityState.Detached;

            if (IsDeadlock(exception))
            {
                throw new ConcurrentOperationException();
            }

            return false;
        }
    }

    public async Task<T> InSerializableTransactionAsync<T>(
        Func<Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.ExecuteInSerializableTransactionAsync(work, cancellationToken);
        }
        catch (Exception exception) when (IsDeadlock(exception))
        {
            throw new ConcurrentOperationException();
        }
    }

    private static bool IsDeadlock(Exception exception)
    {
        Exception? current = exception;
        while (current is not null)
        {
            if (current is SqlException { Number: 1205 })
            {
                return true;
            }

            current = current.InnerException;
        }

        return false;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Map the storage-level race to a domain outcome so the API can answer with a
            // conflict or duplicate instead of a 500.
            throw new ConcurrentOperationException();
        }
    }
}
