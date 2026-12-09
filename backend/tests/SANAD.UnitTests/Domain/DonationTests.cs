using SANAD.Domain.Enums;
using SANAD.Domain.Models;

namespace SANAD.UnitTests.Domain;

public class DonationTests
{
    private static Donation NewDonation() =>
        Donation.Create(Guid.NewGuid(), Guid.NewGuid(), 100m, 2.5m, "EGP", new DateTime(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc));

    [Fact]
    public void Create_StartsPendingWithoutConfirmation()
    {
        var donation = NewDonation();

        Assert.NotEqual(Guid.Empty, donation.Id);
        Assert.Equal(DonationStatus.Pending, donation.Status);
        Assert.Equal(100m, donation.Amount);
        Assert.Equal(2.5m, donation.FeeAmount);
        Assert.Equal("EGP", donation.Currency);
        Assert.Null(donation.ConfirmedAt);
    }

    [Fact]
    public void Create_RejectsEmptyDonorId()
    {
        Assert.Throws<ArgumentException>(() =>
            Donation.Create(Guid.Empty, Guid.NewGuid(), 10m, 0m, "EGP", DateTime.UtcNow));
    }

    [Fact]
    public void Create_RejectsEmptyCategoryId()
    {
        Assert.Throws<ArgumentException>(() =>
            Donation.Create(Guid.NewGuid(), Guid.Empty, 10m, 0m, "EGP", DateTime.UtcNow));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_RejectsNonPositiveAmount(double amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Donation.Create(Guid.NewGuid(), Guid.NewGuid(), (decimal)amount, 0m, "EGP", DateTime.UtcNow));
    }

    [Fact]
    public void Create_RejectsNegativeFee()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Donation.Create(Guid.NewGuid(), Guid.NewGuid(), 10m, -1m, "EGP", DateTime.UtcNow));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_RejectsBlankCurrency(string currency)
    {
        Assert.Throws<ArgumentException>(() =>
            Donation.Create(Guid.NewGuid(), Guid.NewGuid(), 10m, 0m, currency, DateTime.UtcNow));
    }

    [Fact]
    public void MarkSucceeded_SetsStatusAndConfirmedAt()
    {
        var donation = NewDonation();
        var at = new DateTime(2026, 11, 30, 10, 5, 0, DateTimeKind.Utc);

        donation.MarkSucceeded(at);

        Assert.Equal(DonationStatus.Succeeded, donation.Status);
        Assert.Equal(at, donation.ConfirmedAt);
    }

    [Fact]
    public void MarkFailed_LeavesConfirmedAtEmpty()
    {
        var donation = NewDonation();

        donation.MarkFailed();

        Assert.Equal(DonationStatus.Failed, donation.Status);
        Assert.Null(donation.ConfirmedAt);
    }

    [Fact]
    public void MarkSucceeded_AfterFailed_RecordsLatePayment()
    {
        var donation = NewDonation();
        donation.MarkFailed();
        var at = new DateTime(2026, 11, 30, 11, 0, 0, DateTimeKind.Utc);

        donation.MarkSucceeded(at);

        Assert.Equal(DonationStatus.Succeeded, donation.Status);
        Assert.Equal(at, donation.ConfirmedAt);
    }

    [Fact]
    public void MarkRefunded_RequiresSucceeded()
    {
        var donation = NewDonation();

        Assert.Throws<InvalidOperationException>(() => donation.MarkRefunded());

        donation.MarkSucceeded(DateTime.UtcNow);
        donation.MarkRefunded();

        Assert.Equal(DonationStatus.Refunded, donation.Status);
    }

    [Fact]
    public void MarkSucceeded_Twice_Throws()
    {
        var donation = NewDonation();
        donation.MarkSucceeded(DateTime.UtcNow);

        Assert.Throws<InvalidOperationException>(() => donation.MarkSucceeded(DateTime.UtcNow));
    }

    [Fact]
    public void MarkSucceeded_AfterRefunded_Throws()
    {
        var donation = NewDonation();
        donation.MarkSucceeded(DateTime.UtcNow);
        donation.MarkRefunded();

        Assert.Throws<InvalidOperationException>(() => donation.MarkSucceeded(DateTime.UtcNow));
    }

    [Fact]
    public void MarkFailed_AfterSucceeded_Throws()
    {
        var donation = NewDonation();
        donation.MarkSucceeded(DateTime.UtcNow);

        Assert.Throws<InvalidOperationException>(() => donation.MarkFailed());
    }

    [Fact]
    public void MarkFailed_AfterFailed_Throws()
    {
        var donation = NewDonation();
        donation.MarkFailed();

        Assert.Throws<InvalidOperationException>(() => donation.MarkFailed());
    }
}
