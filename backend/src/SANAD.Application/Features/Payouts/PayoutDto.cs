namespace SANAD.Application.Features.Payouts;

/// <summary>
/// Anonymous payout view. It carries the Case ID only and never family identity.
/// </summary>
public sealed record PayoutDto(
    Guid Id,
    Guid CaseId,
    decimal Amount,
    string Status,
    string Method,
    string? Reference,
    bool IsFinal,
    DateTime CreatedAt,
    DateTime? ExecutedAt,
    bool RequiresReconciliation,
    string? ReconciliationReason,
    DateTime? ReconciliationRequiredAt,
    IReadOnlyList<PayoutApprovalDto> Approvals);

public sealed record PayoutApprovalDto(
    Guid Id,
    string Step,
    string ActorId,
    string Decision,
    string? Comment,
    DateTime DecidedAt);
