namespace SANAD.Domain.Exceptions;

/// <summary>
/// Raised when a concurrent request changed the same financial record first (for example two
/// refunds, or two payment webhooks for the same donation). Callers map it to a conflict or a
/// duplicate result instead of an unexplained server error.
/// </summary>
public sealed class ConcurrentOperationException : Exception
{
    public ConcurrentOperationException()
        : base("The record was changed by another request. Reload it and try again.")
    {
    }
}
