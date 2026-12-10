using SANAD.Application.Features.Donations;
using SANAD.Domain.Constants;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Donations;

public class DonationServiceTests
{
    private readonly FakeDonationStore store = new();
    private readonly FakePaymentGateway gateway = new();
    private readonly FixedTimeProvider time = new(new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));
    private readonly DonationCategory category = DonationCategory.Create(DonationCategoryNames.General);

    public DonationServiceTests()
    {
        store.Categories.Add(category);
    }

    private DonationService CreateService(DonationSettings? settings = null) =>
        new(store, new[] { gateway }, settings ?? new DonationSettings(), time);

    private CreateDonationRequest Request(decimal amount) => new() { CategoryId = category.Id, Amount = amount };

    private (Donation Donation, PaymentTransaction Transaction) SeedDonation(bool succeeded)
    {
        var donation = Donation.Create(Guid.NewGuid(), category.Id, 100m, 0m, "EGP", time.Now.UtcDateTime);
        if (succeeded)
        {
            donation.MarkSucceeded(time.Now.UtcDateTime);
        }

        var transaction = PaymentTransaction.Create(donation.Id, "Fake", "ref-1", "Initiated");
        store.Donations.Add(donation);
        store.Transactions.Add(transaction);
        return (donation, transaction);
    }

    [Fact]
    public async Task ListCategories_ReturnsOnlyActive()
    {
        var inactive = DonationCategory.Create(DonationCategoryNames.Health);
        inactive.Deactivate();
        store.Categories.Add(inactive);

        var result = await CreateService().ListCategoriesAsync();

        var item = Assert.Single(result);
        Assert.Equal(DonationCategoryNames.General, item.Name);
    }

    [Fact]
    public async Task Create_ValidRequest_CreatesPendingDonationAndTransaction()
    {
        var service = CreateService(new DonationSettings { FeePercentage = 2.5m });

        var result = await service.CreateAsync("user-1", Request(100m));

        Assert.True(result.Succeeded);
        var donation = Assert.Single(store.Donations);
        Assert.Equal(DonationStatus.Pending, donation.Status);
        Assert.Equal(100m, donation.Amount);
        Assert.Equal(2.5m, donation.FeeAmount);
        Assert.Equal("EGP", donation.Currency);
        var transaction = Assert.Single(store.Transactions);
        Assert.Equal(donation.Id, transaction.DonationId);
        Assert.Equal("Initiated", transaction.Status);
        Assert.Equal("Fake", transaction.Gateway);
        Assert.Equal("https://pay.test/session", result.Value!.PaymentUrl);
        Assert.Equal(time.Now.UtcDateTime.AddMinutes(30), result.Value.ExpiresAt);
        Assert.Single(store.Donors);
    }

    [Fact]
    public async Task Create_SecondDonation_ReusesDonor()
    {
        var service = CreateService();

        await service.CreateAsync("user-1", Request(50m));
        await service.CreateAsync("user-1", Request(60m));

        Assert.Single(store.Donors);
        Assert.Equal(2, store.Donations.Count);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(2000000)]
    [InlineData(10.555)]
    public async Task Create_InvalidAmount_IsRejectedWithoutPersisting(double amount)
    {
        var result = await CreateService().CreateAsync("user-1", Request((decimal)amount));

        Assert.Equal(ServiceStatus.Invalid, result.Status);
        Assert.Empty(store.Donations);
        Assert.Empty(store.Donors);
    }

    [Fact]
    public async Task Create_MissingCategoryOrAmount_IsInvalid()
    {
        var service = CreateService();

        var noCategory = await service.CreateAsync("user-1", new CreateDonationRequest { Amount = 50m });
        var noAmount = await service.CreateAsync("user-1", new CreateDonationRequest { CategoryId = category.Id });

        Assert.Equal(ServiceStatus.Invalid, noCategory.Status);
        Assert.Equal(ServiceStatus.Invalid, noAmount.Status);
    }

    [Fact]
    public async Task Create_UnknownOrInactiveCategory_IsInvalid()
    {
        var service = CreateService();

        var unknown = await service.CreateAsync("user-1", new CreateDonationRequest { CategoryId = Guid.NewGuid(), Amount = 50m });
        category.Deactivate();
        var inactive = await service.CreateAsync("user-1", Request(50m));

        Assert.Equal(ServiceStatus.Invalid, unknown.Status);
        Assert.Equal(ServiceStatus.Invalid, inactive.Status);
    }

    [Fact]
    public async Task Create_DeletedDonor_IsForbidden()
    {
        var donor = Donor.Create("user-1", PreferredChannel.Email);
        donor.SoftDelete(time.Now.UtcDateTime, null);
        store.Donors.Add(donor);

        var result = await CreateService().CreateAsync("user-1", Request(50m));

        Assert.Equal(ServiceStatus.Forbidden, result.Status);
        Assert.Empty(store.Donations);
    }

    [Fact]
    public async Task Create_GatewayFailure_MarksDonationFailedAndReturnsUnavailable()
    {
        gateway.FailCreate = true;

        var result = await CreateService().CreateAsync("user-1", Request(50m));

        Assert.Equal(ServiceStatus.Unavailable, result.Status);
        var donation = Assert.Single(store.Donations);
        Assert.Equal(DonationStatus.Failed, donation.Status);
        Assert.Empty(store.Transactions);
    }

    [Fact]
    public async Task ListMine_ReturnsOnlyOwnDonationsWithCategoryName()
    {
        var service = CreateService();
        await service.CreateAsync("user-1", Request(50m));
        await service.CreateAsync("user-2", Request(70m));

        var mine = await service.ListMineAsync("user-1");

        var item = Assert.Single(mine);
        Assert.Equal(50m, item.Amount);
        Assert.Equal(DonationCategoryNames.General, item.CategoryName);
        Assert.Equal("Pending", item.Status);
    }

    [Fact]
    public async Task ListMine_WithoutDonorRecord_ReturnsEmpty()
    {
        var mine = await CreateService().ListMineAsync("nobody");

        Assert.Empty(mine);
    }

    [Fact]
    public async Task ListAll_ClampsPageSize()
    {
        var service = CreateService();
        for (var index = 0; index < 3; index++)
        {
            await service.CreateAsync($"user-{index}", Request(50m));
        }

        var page = await service.ListAllAsync(1, 2);
        var secondPage = await service.ListAllAsync(2, 2);

        Assert.Equal(2, page.Count);
        Assert.Single(secondPage);
    }

    [Fact]
    public async Task Refund_SucceededDonation_RefundsThroughGateway()
    {
        var (donation, _) = SeedDonation(succeeded: true);

        var result = await CreateService().RefundAsync(donation.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(DonationStatus.Refunded, donation.Status);
        Assert.Equal("Refunded", result.Value!.Status);
        Assert.Equal(["ref-1"], gateway.Refunded);
    }

    [Fact]
    public async Task Refund_UnknownDonation_IsNotFound()
    {
        var result = await CreateService().RefundAsync(Guid.NewGuid());

        Assert.Equal(ServiceStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Refund_PendingDonation_IsConflict()
    {
        var (donation, _) = SeedDonation(succeeded: false);

        var result = await CreateService().RefundAsync(donation.Id);

        Assert.Equal(ServiceStatus.Conflict, result.Status);
        Assert.Empty(gateway.Refunded);
    }

    [Fact]
    public async Task Refund_GatewayFailure_MarksRefundForManualReview()
    {
        var (donation, _) = SeedDonation(succeeded: true);
        gateway.FailRefund = true;

        var result = await CreateService().RefundAsync(donation.Id);

        Assert.Equal(ServiceStatus.Unavailable, result.Status);
        Assert.Equal(DonationStatus.RefundReview, donation.Status);
        Assert.Empty(gateway.Refunded);
    }

    [Theory]
    [InlineData(true, DonationStatus.Refunded, LedgerEntryType.Refund)]
    [InlineData(false, DonationStatus.Succeeded, null)]
    public async Task ResolveRefund_RecordsOutcomeAndOnlyBooksConfirmedRefund(
        bool confirmedRefunded,
        DonationStatus expectedStatus,
        LedgerEntryType? expectedLedgerType)
    {
        var (donation, _) = SeedDonation(succeeded: true);
        donation.MarkRefundPending();
        donation.MarkRefundReview();

        var result = await CreateService().ResolveRefundAsync(
            donation.Id,
            "reviewer-id",
            new ResolveDonationRefundRequest
            {
                ConfirmedRefunded = confirmedRefunded,
                Reason = "Gateway reconciliation completed."
            });

        Assert.True(result.Succeeded);
        Assert.Equal(expectedStatus, donation.Status);
        Assert.Single(store.RefundResolutions);
        Assert.Equal(confirmedRefunded, store.RefundResolutions[0].ConfirmedRefunded);
        Assert.Equal(expectedLedgerType.HasValue ? 1 : 0, store.LedgerEntries.Count);
        if (expectedLedgerType.HasValue)
        {
            Assert.Equal(expectedLedgerType.Value, store.LedgerEntries[0].EntryType);
        }
    }
}
