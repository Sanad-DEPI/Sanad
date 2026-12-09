namespace SANAD.Domain.Exceptions;

/// <summary>Raised when an operation would break a payout workflow rule.</summary>
public sealed class PayoutRuleViolationException(string message) : Exception(message);
