using SANAD.Application.Features.Donations;

namespace SANAD.UnitTests.Features.Donations;

public class DonationFeeCalculatorTests
{
    [Theory]
    [InlineData(100, 2.5, 2.5)]
    [InlineData(33.33, 3, 1.0)]
    [InlineData(10, 0, 0)]
    [InlineData(10.10, 5, 0.51)]
    public void Calculate_RoundsToTwoDecimalsAwayFromZero(double amount, double percentage, double expected)
    {
        var fee = DonationFeeCalculator.Calculate((decimal)amount, (decimal)percentage);

        Assert.Equal((decimal)expected, fee);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-10, 1)]
    [InlineData(10, -1)]
    [InlineData(10, 101)]
    public void Calculate_RejectsOutOfRangeInput(double amount, double percentage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DonationFeeCalculator.Calculate((decimal)amount, (decimal)percentage));
    }
}
