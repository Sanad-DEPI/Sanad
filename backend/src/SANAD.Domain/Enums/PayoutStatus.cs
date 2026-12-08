namespace SANAD.Domain.Enums;

/// <summary>
/// Approved workflow values plus the approved cancellation outcome for a withdrawn case.
/// </summary>
public enum PayoutStatus
{
    Requested,
    Authorized,
    AuditApproved,
    Returned,
    Executed,
    Failed,
    Cancelled
}
