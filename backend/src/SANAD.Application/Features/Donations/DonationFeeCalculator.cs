namespace SANAD.Application.Features.Donations;

public static class DonationFeeCalculator
{
    public static decimal Calculate(decimal amount, decimal feePercentage)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
        }

        if (feePercentage < 0 || feePercentage > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(feePercentage), "Fee percentage must be between 0 and 100.");
        }

        return Math.Round(amount * feePercentage / 100m, 2, MidpointRounding.AwayFromZero);
    }
}
