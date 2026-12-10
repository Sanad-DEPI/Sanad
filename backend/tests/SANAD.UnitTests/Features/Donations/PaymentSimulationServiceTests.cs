using SANAD.Application.Features.Donations;
using SANAD.Domain.Constants;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Donations;

public class PaymentSimulationServiceTests
{
    private readonly FakeDonationStore store = new();
    private readonly FakePaymentGateway gateway = new();
    private readonly FixedTimeProvider time = new(new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));
    private readonly Donor donor = Donor.Create("user-1", PreferredChannel.Email);
    private readonly Donation donation;
    private readonly PaymentTransaction transaction;

    public PaymentSimulationServiceTests()
    {
        var category = DonationCategory.Create(DonationCategoryNames.General);
        store.Categories.Add(category);
        store.Donors.Add(donor);
        donation = Donation.Create(donor.Id, category.Id, 100m, 0m, "EGP", time.Now.UtcDateTime);
        transaction = PaymentTransaction.Create(donation.Id, "Fake", "ref-1", "Initiated");
        store.Donations.Add(donation);
        store.Transactions.Add(transaction);
    }

    private PaymentSimulationService CreateService() =>
        new(store, new PaymentWebhookService(store, new[] { gateway }, time), new[] { gateway });

    [Fact]
    public async Task Simulate_OwnPaymentSuccess_MarksDonationSucceeded()
    {
        var result = await CreateService().SimulateAsync("user-1", "ref-1", true);

        Assert.True(result.Succeeded);
        Assert.Equal(WebhookOutcome.Processed, result.Value);
        Assert.Equal(DonationStatus.Succeeded, donation.Status);
        Assert.Equal("Succeeded", transaction.Status);
        Assert.NotNull(transaction.PayloadHash);
    }

    [Fact]
    public async Task Simulate_OwnPaymentFailure_MarksDonationFailed()
    {
        var result = await CreateService().SimulateAsync("user-1", "ref-1", false);

        Assert.Equal(WebhookOutcome.Processed, result.Value);
        Assert.Equal(DonationStatus.Failed, donation.Status);
    }

    [Fact]
    public async Task Simulate_Twice_ReturnsDuplicateWithoutChangingState()
    {
        var service = CreateService();
        await service.SimulateAsync("user-1", "ref-1", true);
        var confirmedAt = donation.ConfirmedAt;

        var second = await service.SimulateAsync("user-1", "ref-1", false);

        Assert.True(second.Succeeded);
        Assert.Equal(WebhookOutcome.Duplicate, second.Value);
        Assert.Equal(DonationStatus.Succeeded, donation.Status);
        Assert.Equal(confirmedAt, donation.ConfirmedAt);
    }

    [Fact]
    public async Task Simulate_AnotherUsersPayment_IsNotFoundAndChangesNothing()
    {
        store.Donors.Add(Donor.Create("user-2", PreferredChannel.Email));

        var result = await CreateService().SimulateAsync("user-2", "ref-1", true);

        Assert.Equal(ServiceStatus.NotFound, result.Status);
        Assert.Equal(DonationStatus.Pending, donation.Status);
    }

    [Fact]
    public async Task Simulate_UserWithoutDonorRecord_IsNotFound()
    {
        var result = await CreateService().SimulateAsync("nobody", "ref-1", true);

        Assert.Equal(ServiceStatus.NotFound, result.Status);
        Assert.Equal(DonationStatus.Pending, donation.Status);
    }

    [Fact]
    public async Task SimulateGuest_ValidReceiptTokenMarksGuestDonationSucceeded()
    {
        var guest = Donation.CreateGuest("guest@example.test", "guest-token", 100m, 0m, "EGP", time.Now.UtcDateTime);
        var guestTransaction = PaymentTransaction.Create(guest.Id, "Fake", "guest-ref", "Initiated");
        store.Donations.Add(guest);
        store.Transactions.Add(guestTransaction);

        var result = await CreateService().SimulateGuestAsync("guest-ref", "guest-token", true);

        Assert.True(result.Succeeded);
        Assert.Equal(WebhookOutcome.Processed, result.Value);
        Assert.Equal(DonationStatus.Succeeded, guest.Status);
    }

    [Fact]
    public async Task SimulateGuest_InvalidReceiptTokenDoesNotChangeDonation()
    {
        var guest = Donation.CreateGuest("guest@example.test", "guest-token", 100m, 0m, "EGP", time.Now.UtcDateTime);
        var guestTransaction = PaymentTransaction.Create(guest.Id, "Fake", "guest-ref", "Initiated");
        store.Donations.Add(guest);
        store.Transactions.Add(guestTransaction);

        var result = await CreateService().SimulateGuestAsync("guest-ref", "wrong-token", true);

        Assert.Equal(ServiceStatus.NotFound, result.Status);
        Assert.Equal(DonationStatus.Pending, guest.Status);
    }

    [Fact]
    public async Task Simulate_UnknownReference_IsNotFound()
    {
        var result = await CreateService().SimulateAsync("user-1", "missing", true);

        Assert.Equal(ServiceStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Simulate_WhenGatewayDoesNotSupportIt_IsConflictAndChangesNothing()
    {
        gateway.SupportsSimulation = false;

        var result = await CreateService().SimulateAsync("user-1", "ref-1", true);

        Assert.Equal(ServiceStatus.Conflict, result.Status);
        Assert.Equal(DonationStatus.Pending, donation.Status);
    }
}
