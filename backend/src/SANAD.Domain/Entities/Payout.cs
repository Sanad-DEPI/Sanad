using SANAD.Domain.Enums;
using SANAD.Domain.Exceptions;

namespace SANAD.Domain.Entities;

/// <summary>
/// A release of funds for a case. Workflow: Manager authorizes, Payout Auditor reviews,
/// Treasurer executes. Financial record: never physically deleted.
///
/// Approved transitions: Requested -> Authorized -> AuditApproved | Returned; AuditApproved -> Executed.
/// Proposed transitions (pending approval): Returned -> Authorized (Manager re-authorizes),
/// AuditApproved -> Failed -> AuditApproved (Treasurer retry on the same audited payout).
/// </summary>
public class Payout
{
    public Guid Id { get; set; }

    /// <summary>FK to CASE (owned by Module 1).</summary>
    public Guid CaseId { get; set; }

    public decimal Amount { get; set; }

    public PayoutStatus Status { get; set; }

    public PayoutMethod Method { get; set; }

    /// <summary>Transfer reference recorded by the Treasurer on execution.</summary>
    public string? Reference { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ExecutedAt { get; set; }

    /// <summary>
    /// Set by the Manager when this is the last payout for the case. Executing it closes the case.
    /// Proposed field, pending ERD approval.
    /// </summary>
    public bool IsFinal { get; set; }

    /// <summary>
    /// Optimistic concurrency token, replaced on every state change so two people cannot
    /// act on the same payout at the same time. Proposed field, pending ERD approval.
    /// </summary>
    public Guid ConcurrencyStamp { get; set; }

    /// <summary>
    /// True when the transfer was executed but the follow-up step (closing the case after the
    /// final payout) failed. The payout stays Executed and must never be executed again; the
    /// Manager resolves the case state through the reconciliation action instead.
    /// </summary>
    public bool RequiresReconciliation { get; set; }

    public string? ReconciliationReason { get; set; }

    public DateTime? ReconciliationRequiredAt { get; set; }

    public ICollection<PayoutApproval> Approvals { get; set; } = new List<PayoutApproval>();

    public ICollection<PayoutAllocationSource> AllocationSources { get; set; } = new List<PayoutAllocationSource>();

    public static Payout Create(Guid caseId, decimal amount, PayoutMethod method, DateTime now, bool isFinal = false)
    {
        if (caseId == Guid.Empty)
        {
            throw new PayoutRuleViolationException("A case is required.");
        }

        EnsurePositive(amount);

        return new Payout
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            Amount = amount,
            Status = PayoutStatus.Requested,
            Method = method,
            CreatedAt = now,
            IsFinal = isFinal,
            ConcurrencyStamp = Guid.NewGuid()
        };
    }

    /// <summary>Manager authorizes a new request, or re-authorizes a payout the auditor returned.</summary>
    public PayoutApproval Authorize(string actorId, decimal? amount, DateTime now, bool? isFinal = null)
    {
        if (Status is not (PayoutStatus.Requested or PayoutStatus.Returned))
        {
            throw Invalid("authorized");
        }

        EnsureNoOtherStep(actorId, PayoutApprovalStep.ManagerAuthorize);

        if (amount.HasValue)
        {
            EnsurePositive(amount.Value);
            Amount = amount.Value;
        }

        if (isFinal.HasValue)
        {
            IsFinal = isFinal.Value;
        }

        Status = PayoutStatus.Authorized;
        Touch();
        return Record(PayoutApprovalStep.ManagerAuthorize, actorId, PayoutApprovalDecision.Approved, null, now);
    }

    public PayoutApproval ApproveAudit(string actorId, string? comment, DateTime now)
    {
        RequireStatus(PayoutStatus.Authorized, "approved by the auditor");
        EnsureNoOtherStep(actorId, PayoutApprovalStep.AuditorCheck);

        Status = PayoutStatus.AuditApproved;
        Touch();
        return Record(PayoutApprovalStep.AuditorCheck, actorId, PayoutApprovalDecision.Approved, Clean(comment), now);
    }

    public PayoutApproval ReturnToManager(string actorId, string? reason, DateTime now)
    {
        RequireStatus(PayoutStatus.Authorized, "returned");
        EnsureNoOtherStep(actorId, PayoutApprovalStep.AuditorCheck);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new PayoutRuleViolationException("A reason is required when returning a payout.");
        }

        Status = PayoutStatus.Returned;
        Touch();
        return Record(PayoutApprovalStep.AuditorCheck, actorId, PayoutApprovalDecision.Returned, reason.Trim(), now);
    }

    public PayoutApproval Execute(string actorId, string? reference, DateTime now)
    {
        RequireStatus(PayoutStatus.AuditApproved, "executed");
        EnsureNoOtherStep(actorId, PayoutApprovalStep.TreasurerExecute);

        if (string.IsNullOrWhiteSpace(reference))
        {
            throw new PayoutRuleViolationException("A transfer reference is required to execute a payout.");
        }

        Status = PayoutStatus.Executed;
        Reference = reference.Trim();
        ExecutedAt = now;
        Touch();
        return Record(PayoutApprovalStep.TreasurerExecute, actorId, PayoutApprovalDecision.Approved, null, now);
    }

    /// <summary>The transfer was attempted and failed. The audited amount stays locked.</summary>
    public void MarkFailed(string actorId)
    {
        RequireStatus(PayoutStatus.AuditApproved, "marked as failed");
        EnsureNoOtherStep(actorId, PayoutApprovalStep.TreasurerExecute);
        Status = PayoutStatus.Failed;
        Touch();
    }

    /// <summary>Retry on the same audited payout, with the same locked amount and no new review.</summary>
    public void Retry(string actorId)
    {
        RequireStatus(PayoutStatus.Failed, "retried");
        EnsureNoOtherStep(actorId, PayoutApprovalStep.TreasurerExecute);
        Status = PayoutStatus.AuditApproved;
        Touch();
    }

    public void CancelForCaseWithdrawal()
    {
        if (Status is PayoutStatus.Executed or PayoutStatus.Cancelled)
        {
            return;
        }

        Status = PayoutStatus.Cancelled;
        AllocationSources.Clear();
        Touch();
    }

    public void MarkReconciliationRequired(string reason, DateTime now)
    {
        RequiresReconciliation = true;
        ReconciliationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        ReconciliationRequiredAt = now;
        Touch();
    }

    public void ClearReconciliation()
    {
        if (!RequiresReconciliation)
        {
            return;
        }

        RequiresReconciliation = false;
        ReconciliationReason = null;
        ReconciliationRequiredAt = null;
        Touch();
    }

    private void Touch() => ConcurrencyStamp = Guid.NewGuid();

    private PayoutApproval Record(
        PayoutApprovalStep step,
        string actorId,
        PayoutApprovalDecision decision,
        string? comment,
        DateTime now)
    {
        var approval = new PayoutApproval
        {
            Id = Guid.NewGuid(),
            PayoutId = Id,
            Step = step,
            ActorId = actorId,
            Decision = decision,
            Comment = comment,
            DecidedAt = now
        };

        Approvals.Add(approval);
        return approval;
    }

    private void RequireStatus(PayoutStatus expected, string action)
    {
        if (Status != expected)
        {
            throw Invalid(action);
        }
    }

    // A user may repeat the same step (re-authorize after a return) but never hold a second, different step.
    private void EnsureNoOtherStep(string actorId, PayoutApprovalStep step)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            throw new PayoutRuleViolationException("An acting user is required.");
        }

        if (Approvals.Any(a => a.ActorId == actorId && a.Step != step))
        {
            throw new PayoutRuleViolationException(
                "A user cannot perform more than one approval step on the same payout.");
        }
    }

    private static void EnsurePositive(decimal amount)
    {
        if (amount <= 0)
        {
            throw new PayoutRuleViolationException("The payout amount must be greater than zero.");
        }
    }

    private PayoutRuleViolationException Invalid(string action) =>
        new($"A payout in status '{Status}' cannot be {action}.");

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
