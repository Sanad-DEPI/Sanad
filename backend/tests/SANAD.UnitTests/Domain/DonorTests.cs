using SANAD.Domain.Enums;
using SANAD.Domain.Models;

namespace SANAD.UnitTests.Domain;

public class DonorTests
{
    [Fact]
    public void Create_SetsDefaults()
    {
        var donor = Donor.Create("user-1", PreferredChannel.Email);

        Assert.NotEqual(Guid.Empty, donor.Id);
        Assert.Equal("user-1", donor.UserId);
        Assert.Equal(PreferredChannel.Email, donor.PreferredChannel);
        Assert.False(donor.OptOutNonEssential);
        Assert.False(donor.IsDeleted);
        Assert.Null(donor.DeletedAt);
        Assert.Null(donor.DeletedById);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsBlankUserId(string userId)
    {
        Assert.Throws<ArgumentException>(() => Donor.Create(userId, PreferredChannel.Sms));
    }

    [Fact]
    public void Create_RejectsUnknownChannel()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Donor.Create("user-1", (PreferredChannel)99));
    }

    [Fact]
    public void UpdatePreferences_ChangesValues()
    {
        var donor = Donor.Create("user-1", PreferredChannel.Email);

        donor.UpdatePreferences(PreferredChannel.Sms, true);

        Assert.Equal(PreferredChannel.Sms, donor.PreferredChannel);
        Assert.True(donor.OptOutNonEssential);
    }

    [Fact]
    public void SoftDelete_SetsDeletedAtAndActor()
    {
        var donor = Donor.Create("user-1", PreferredChannel.Email);
        var at = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

        donor.SoftDelete(at, "admin-1");

        Assert.True(donor.IsDeleted);
        Assert.Equal(at, donor.DeletedAt);
        Assert.Equal("admin-1", donor.DeletedById);
    }

    [Fact]
    public void SoftDelete_AllowsSystemInitiatedDeletion()
    {
        var donor = Donor.Create("user-1", PreferredChannel.Email);

        donor.SoftDelete(DateTime.UtcNow, null);

        Assert.True(donor.IsDeleted);
        Assert.NotNull(donor.DeletedAt);
        Assert.Null(donor.DeletedById);
    }

    [Fact]
    public void SoftDelete_TwiceThrows()
    {
        var donor = Donor.Create("user-1", PreferredChannel.Email);
        donor.SoftDelete(DateTime.UtcNow, null);

        Assert.Throws<InvalidOperationException>(() => donor.SoftDelete(DateTime.UtcNow, null));
    }

    [Fact]
    public void UpdatePreferences_OnDeletedDonorThrows()
    {
        var donor = Donor.Create("user-1", PreferredChannel.Email);
        donor.SoftDelete(DateTime.UtcNow, null);

        Assert.Throws<InvalidOperationException>(() => donor.UpdatePreferences(PreferredChannel.Sms, false));
    }
}
