using SANAD.Application.Features.Donations;
using SANAD.Domain.Constants;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Donations;

public class PaymentWebhookServiceTests
{
    private readonly FakeDonationStore store = new();
    private readonly FakePaymentGateway gateway = new();
    private readonly FixedTimeProvider time = new(new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));
    private readonly IReadOnlyDictionary<string, string> parameters = new Dictionary<string, string>();
    private readonly Donation donation;
    private readonly PaymentTransaction transaction;

    public PaymentWebhookServiceTests()
    {
        var category = DonationCategory.Create(DonationCategoryNames.General);
        store.Categories.Add(category);
        donation = Donation.Create(Guid.NewGuid(), category.Id, 100m, 0m, "EGP", time.Now.UtcDateTime);
        transaction = PaymentTransaction.Create(donation.Id, "Fake", "ref-1", "Initiated");
        store.Donations.Add(donation);
        store.Transactions.Add(transaction);
    }

    private PaymentWebhookService CreateService() =>         new(store, new[] { gateway }, time);

    [Fact]
    public async Task Handle_SuccessEvent_MarksDonationSucceeded()
    {
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", true);

        var outcome = await CreateService().HandleAsync("{\"id\":1}", parameters);

        Assert.Equal(WebhookOutcome.Processed, outcome);
        Assert.Equal(DonationStatus.Succeeded, donation.Status);
        Assert.Equal(time.Now.UtcDateTime, donation.ConfirmedAt);
        Assert.Equal("Succeeded", transaction.Status);
        Assert.NotNull(transaction.PayloadHash);
        Assert.Equal(time.Now.UtcDateTime, transaction.WebhookReceivedAt);
    }

    [Fact]
    public async Task Handle_SuccessEvent_StoresGatewayTransactionId()
    {
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", true, false, "tx-9");

        await CreateService().HandleAsync("{\"id\":1}", parameters);

        Assert.Equal("tx-9", transaction.GatewayTransactionId);
    }

    [Fact]
    public async Task Handle_FailureEvent_MarksDonationFailed()
    {
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", false);

        var outcome = await CreateService().HandleAsync("{\"id\":1}", parameters);

        Assert.Equal(WebhookOutcome.Processed, outcome);
        Assert.Equal(DonationStatus.Failed, donation.Status);
        Assert.Null(donation.ConfirmedAt);
        Assert.Equal("Failed", transaction.Status);
    }

    [Fact]
    public async Task Handle_IgnoredEvent_ChangesNothing()
    {
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", false, true);

        var outcome = await CreateService().HandleAsync("{\"id\":1}", parameters);

        Assert.Equal(WebhookOutcome.Ignored, outcome);
        Assert.Equal(DonationStatus.Pending, donation.Status);
        Assert.Equal("Initiated", transaction.Status);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task Handle_InvalidSignature_ChangesNothing()
    {
        gateway.NextWebhookEvent = null;

        var outcome = await CreateService().HandleAsync("{\"id\":1}", parameters);

        Assert.Equal(WebhookOutcome.InvalidSignature, outcome);
        Assert.Equal(DonationStatus.Pending, donation.Status);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task Handle_UnknownReference_IsReported()
    {
        gateway.NextWebhookEvent = new GatewayWebhookEvent("missing", true);

        var outcome = await CreateService().HandleAsync("{\"id\":1}", parameters);

        Assert.Equal(WebhookOutcome.UnknownReference, outcome);
        Assert.Equal(DonationStatus.Pending, donation.Status);
    }

    [Fact]
    public async Task Handle_Replay_IsIdempotent()
    {
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", true);
        var service = CreateService();
        await service.HandleAsync("{\"id\":1}", parameters);
        var confirmedAt = donation.ConfirmedAt;
        var saves = store.SaveCount;
        time.Now = time.Now.AddMinutes(5);

        var outcome = await service.HandleAsync("{\"id\":1}", parameters);

        Assert.Equal(WebhookOutcome.Duplicate, outcome);
        Assert.Equal(confirmedAt, donation.ConfirmedAt);
        Assert.Equal(saves, store.SaveCount);
    }

    [Fact]
    public async Task Handle_FailureEventAfterSuccess_DoesNotChangeFinalState()
    {
        var service = CreateService();
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", true);
        await service.HandleAsync("{\"id\":1}", parameters);
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", false);

        var outcome = await service.HandleAsync("{\"id\":2}", parameters);

        Assert.Equal(WebhookOutcome.Duplicate, outcome);
        Assert.Equal(DonationStatus.Succeeded, donation.Status);
    }

    [Fact]
    public async Task Handle_SuccessAfterFailure_RecordsLatePayment()
    {
        var service = CreateService();
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", false);
        await service.HandleAsync("{\"id\":1}", parameters);
        time.Now = time.Now.AddMinutes(40);
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", true, false, "tx-9");

        var outcome = await service.HandleAsync("{\"id\":2}", parameters);

        Assert.Equal(WebhookOutcome.Processed, outcome);
        Assert.Equal(DonationStatus.Succeeded, donation.Status);
        Assert.Equal(time.Now.UtcDateTime, donation.ConfirmedAt);
        Assert.Equal("tx-9", transaction.GatewayTransactionId);
    }

    [Fact]
    public async Task Handle_FailureAfterFailure_IsDuplicate()
    {
        var service = CreateService();
        gateway.NextWebhookEvent = new GatewayWebhookEvent("ref-1", false);
        await service.HandleAsync("{\"id\":1}", parameters);
        var saves = store.SaveCount;

        var outcome = await service.HandleAsync("{\"id\":2}", parameters);

        Assert.Equal(WebhookOutcome.Duplicate, outcome);
        // The distinct payload is recorded for idempotency, but it changes no donation state, so
        // exactly one save (the event row) is added and the donation stays Failed.
        Assert.Equal(saves + 1, store.SaveCount);
        Assert.Equal(DonationStatus.Failed, donation.Status);
    }
}
