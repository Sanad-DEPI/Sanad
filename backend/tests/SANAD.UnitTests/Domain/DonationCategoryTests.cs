using SANAD.Domain.Constants;
using SANAD.Domain.Models;

namespace SANAD.UnitTests.Domain;

public class DonationCategoryTests
{
    [Theory]
    [InlineData(DonationCategoryNames.General)]
    [InlineData(DonationCategoryNames.Food)]
    [InlineData(DonationCategoryNames.Education)]
    [InlineData(DonationCategoryNames.Health)]
    [InlineData(DonationCategoryNames.Clothing)]
    [InlineData(DonationCategoryNames.Housing)]
    [InlineData(DonationCategoryNames.EmergencyRelief)]
    [InlineData(DonationCategoryNames.OrphanSupport)]
    public void Create_AcceptsKnownNames(string name)
    {
        var category = DonationCategory.Create(name);

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal(name, category.Name);
        Assert.True(category.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Other")]
    public void Create_RejectsUnknownNames(string name)
    {
        Assert.Throws<ArgumentException>(() => DonationCategory.Create(name));
    }

    [Fact]
    public void DeactivateAndActivate_ToggleIsActive()
    {
        var category = DonationCategory.Create(DonationCategoryNames.General);

        category.Deactivate();
        Assert.False(category.IsActive);

        category.Activate();
        Assert.True(category.IsActive);
    }
}
