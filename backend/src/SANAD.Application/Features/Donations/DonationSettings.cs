namespace SANAD.Application.Features.Donations;

public sealed class DonationSettings
{
    public const string SectionName = "Donations";

    public string Currency { get; set; } = "EGP";
    public decimal MinAmount { get; set; } = 10m;
    public decimal MaxAmount { get; set; } = 1_000_000m;
    public decimal FeePercentage { get; set; }
    public int ExpiryMinutes { get; set; } = 30;
}
