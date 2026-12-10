using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SANAD.Application.Features.Donations;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Configuration;
using SANAD.Infrastructure.Payments;
using SANAD.Infrastructure.Persistence;
using SANAD.Infrastructure.Persistence.Repositories;

namespace SANAD.IntegrationTests;

public sealed class ConcurrentPaymentTests(SqlServerTestDatabase database)
    : IClassFixture<SqlServerTestDatabase>
{
    private const int Deliveries = 8;

    private readonly System.Collections.Concurrent.ConcurrentBag<string> _errors = new();
    private const decimal Amount = 250m;
    private const decimal Fee = 5m;

    [Fact]
    public async Task Parallel_Duplicate_Webhooks_Credit_The_Donation_Exactly_Once()
    {
        EnsureAvailable();
        var (donationId, gatewayRef) = await SeedPendingDonationAsync();
        var payload = $"{{\"ref\":\"{gatewayRef}\",\"success\":true}}";

        var burst = await Task.WhenAll(Enumerable.Range(0, Deliveries)
            .Select(_ => Task.Run(() => DeliverAsync(gatewayRef, payload))));

        var retries = new List<WebhookOutcome?>();
        for (var attempt = 0; attempt < 3; attempt++)
        {
            retries.Add(await DeliverAsync(gatewayRef, payload));
        }

        var processed = burst.Concat(retries).Count(outcome => outcome == WebhookOutcome.Processed);
        Assert.Equal(1, processed);

        await using var verify = database.CreateContext();
        var donation = await verify.Donations.AsNoTracking().SingleAsync(item => item.Id == donationId);
        Assert.Equal(DonationStatus.Succeeded, donation.Status);

        Assert.Equal(1, await verify.PaymentWebhookEvents.CountAsync(item => item.GatewayRef == gatewayRef));

        var ledger = await verify.LedgerEntries.AsNoTracking()
            .Where(entry => entry.DonationId == donationId)
            .ToListAsync();
        Assert.Equal(2, ledger.Count);
        Assert.Equal(Amount, ledger.Single(entry => entry.EntryType == LedgerEntryType.Donation).Amount);
        Assert.Equal(Fee, ledger.Single(entry => entry.EntryType == LedgerEntryType.Fee).Amount);
    }

    [Fact]
    public async Task Parallel_Duplicate_Webhooks_Do_Not_Surface_Errors_To_The_Gateway()
    {
        EnsureAvailable();
        var (_, gatewayRef) = await SeedPendingDonationAsync();
        var payload = $"{{\"ref\":\"{gatewayRef}\",\"success\":true}}";

        var burst = await Task.WhenAll(Enumerable.Range(0, Deliveries)
            .Select(_ => Task.Run(() => DeliverAsync(gatewayRef, payload))));

        Assert.True(_errors.IsEmpty, string.Join(" | ", _errors));
        Assert.DoesNotContain(null, burst);
        Assert.Equal(1, burst.Count(outcome => outcome == WebhookOutcome.Processed));
    }

    [Fact]
    public async Task Two_Different_Donations_Confirmed_At_The_Same_Time_Are_Both_Credited()
    {
        EnsureAvailable();
        var first = await SeedPendingDonationAsync();
        var second = await SeedPendingDonationAsync();

        var results = await Task.WhenAll(
            Task.Run(() => DeliverAsync(first.GatewayRef, $"{{\"ref\":\"{first.GatewayRef}\"}}")),
            Task.Run(() => DeliverAsync(second.GatewayRef, $"{{\"ref\":\"{second.GatewayRef}\"}}")));

        foreach (var (donationId, gatewayRef) in new[] { first, second })
        {
            var payload = $"{{\"ref\":\"{gatewayRef}\"}}";
            await DeliverAsync(gatewayRef, payload);

            await using var verify = database.CreateContext();
            var donation = await verify.Donations.AsNoTracking().SingleAsync(item => item.Id == donationId);
            Assert.Equal(DonationStatus.Succeeded, donation.Status);
            Assert.Equal(2, await verify.LedgerEntries.CountAsync(entry => entry.DonationId == donationId));
        }

        Assert.All(results, outcome => Assert.NotEqual(WebhookOutcome.UnknownReference, outcome));
    }

    private async Task<WebhookOutcome?> DeliverAsync(string gatewayRef, string payload)
    {
        await using var db = database.CreateContext();
        var gateway = new FakePaymentGateway(
            new FakeGatewayOptions { WebhookSecret = "unused-in-this-test" },
            false,
            NullLogger<FakePaymentGateway>.Instance);
        var service = new PaymentWebhookService(new DonationStore(db), new[] { gateway }, TimeProvider.System);

        try
        {
            return await service.HandleVerifiedAsync(
                new GatewayWebhookEvent(gatewayRef, true, false, $"txn-{gatewayRef}"),
                payload);
        }
        catch (Exception exception)
        {
            _errors.Add($"{exception.GetType().Name}: {exception.Message}");
            return null;
        }
    }

    private async Task<(Guid DonationId, string GatewayRef)> SeedPendingDonationAsync()
    {
        await using var db = database.CreateContext();
        var donation = Donation.CreateGuest(
            $"race-{Guid.NewGuid():N}@example.test",
            Guid.NewGuid().ToString("N"),
            Amount,
            Fee,
            "EGP",
            DateTime.UtcNow);
        var gatewayRef = $"race-ref-{Guid.NewGuid():N}";

        db.Donations.Add(donation);
        db.PaymentTransactions.Add(PaymentTransaction.Create(donation.Id, "Fake", gatewayRef, "Pending"));
        await db.SaveChangesAsync();

        return (donation.Id, gatewayRef);
    }

    private void EnsureAvailable()
    {
        if (!database.IsAvailable)
        {
            throw Xunit.Sdk.SkipException.ForSkip(
                $"SQL Server is not available (set {SqlServerTestDatabase.ConnectionVariable} or install LocalDB): {database.UnavailableReason}");
        }
    }
}
