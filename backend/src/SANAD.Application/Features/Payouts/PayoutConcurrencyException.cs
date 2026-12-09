namespace SANAD.Application.Features.Payouts;

/// <summary>Raised when a payout was changed by someone else between loading and saving it.</summary>
public sealed class PayoutConcurrencyException()
    : Exception("The payout was changed by someone else. Reload it and try again.");
