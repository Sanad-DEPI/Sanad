using SANAD.Application.Features.Donations;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Donations;

public class DonationExpiryServiceTests
{
    private readonly FakeDonationStore store = new();
    private readonly FixedTimeProvider time = new(new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));

    private Donation AddDonation(int minutesOld, bool succeeded = false)
    {
        var donation = Donation.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            50m,
            0m,
            "EGP",
            time.Now.UtcDateTime.AddMinutes(-minutesOld));
        if (succeeded)
        {
            donation.MarkSucceeded(time.Now.UtcDateTime);
        }

        store.Donations.Add(donation);
        return donation;
    }

    private DonationExpiryService CreateService() => new(store, new DonationSettings(), time);

    [Fact]
    public async Task ExpirePending_FailsOnlyOldPendingDonations()
    {
        var old = AddDonation(minutesOld: 31);
        var recent = AddDonation(minutesOld: 5);
        var paid = AddDonation(minutesOld: 120, succeeded: true);

        var count = await CreateService().ExpirePendingAsync();

        Assert.Equal(1, count);
        Assert.Equal(DonationStatus.Failed, old.Status);
        Assert.Equal(DonationStatus.Pending, recent.Status);
        Assert.Equal(DonationStatus.Succeeded, paid.Status);
        Assert.Equal(1, store.SaveCount);
    }

    [Fact]
    public async Task ExpirePending_WithNothingToExpire_DoesNotSave()
    {
        AddDonation(minutesOld: 5);

        var count = await CreateService().ExpirePendingAsync();

        Assert.Equal(0, count);
        Assert.Equal(0, store.SaveCount);
    }
}
