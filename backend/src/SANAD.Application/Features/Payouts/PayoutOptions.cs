namespace SANAD.Application.Features.Payouts;

/// <summary>
/// Payout limits. Defaults are the values proposed for approval and can be overridden
/// from the "Payouts" configuration section.
/// </summary>
public sealed class PayoutOptions
{
    public const string SectionName = "Payouts";

    /// <summary>Largest amount a single payout may have, in EGP.</summary>
    public decimal MaxAmount { get; set; } = 6000m;

    /// <summary>Days that must pass after a case's last executed payout before the next one.</summary>
    public int MinDaysBetweenPayouts { get; set; } = 30;
}
