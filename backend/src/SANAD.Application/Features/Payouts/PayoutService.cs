using SANAD.Application.Common;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Module5;
using SANAD.Application.Features.Scoring;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Exceptions;

namespace SANAD.Application.Features.Payouts;

public sealed class PayoutService(
    IPayoutRepository payouts,
    ICaseRepository cases,
    ICaseService caseService,
    IScoreResultRepository scores,
    PayoutOptions options,
    TimeProvider timeProvider,
    IBusinessNotificationPublisher? notifications = null) : IPayoutService
{
    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<ApiResponse<PayoutDto>> CreateAsync(
        string actorId,
        CreatePayoutRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return ApiResponse<PayoutDto>.Fail("User identifier is required.");
        }

        var amountError = ValidateAmount(request.Amount);
        if (amountError is not null)
        {
            return ApiResponse<PayoutDto>.Fail(amountError);
        }

        if (!TryParseMethod(request.Method, out var method))
        {
            return ApiResponse<PayoutDto>.Fail("Payout method must be Bank, Wallet, or Cash.");
        }

        var caseCheck = await CheckCaseAsync(request.CaseId, cancellationToken);
        if (caseCheck is not null)
        {
            return ApiResponse<PayoutDto>.Fail(caseCheck);
        }

        if (await payouts.HasOpenPayoutForCaseAsync(request.CaseId, null, cancellationToken))
        {
            return ApiResponse<PayoutDto>.Fail(
                "This case already has a payout in progress. A new payout is allowed after it is executed.");
        }

        var periodError = await CheckPeriodAsync(request.CaseId, null, cancellationToken);
        if (periodError is not null)
        {
            return ApiResponse<PayoutDto>.Fail(periodError);
        }

        try
        {
            var payout = Payout.Create(request.CaseId, request.Amount, method, Now, request.IsFinal);
            await payouts.AddAsync(payout, cancellationToken);
            await payouts.SaveChangesAsync(cancellationToken);
            return ApiResponse<PayoutDto>.Ok(ToDto(payout));
        }
        catch (PayoutRuleViolationException exception)
        {
            return ApiResponse<PayoutDto>.Fail(exception.Message);
        }
    }

    public async Task<ApiResponse<IReadOnlyList<PayoutDto>>> GetAsync(
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IReadOnlyCollection<PayoutStatus>? statuses = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TryParseEnum<PayoutStatus>(status, out var parsed))
            {
                return ApiResponse<IReadOnlyList<PayoutDto>>.Fail("Unknown payout status.");
            }

            statuses = [parsed];
        }

        var items = await payouts.GetAsync(statuses, page, pageSize, cancellationToken);
        return ApiResponse<IReadOnlyList<PayoutDto>>.Ok(items.Select(ToDto).ToList());
    }

    public async Task<ApiResponse<PayoutDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var payout = await payouts.GetByIdAsync(id, cancellationToken);
        return payout is null
            ? ApiResponse<PayoutDto>.Fail("Payout not found.")
            : ApiResponse<PayoutDto>.Ok(ToDto(payout));
    }

    public async Task<ApiResponse<PayoutDto>> AuthorizeAsync(
        Guid id,
        string actorId,
        AuthorizePayoutRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Amount.HasValue)
        {
            var amountError = ValidateAmount(request.Amount.Value);
            if (amountError is not null)
            {
                return ApiResponse<PayoutDto>.Fail(amountError);
            }
        }

        return await TransitionAsync(id, cancellationToken, payout =>
            payout.Authorize(actorId, request.Amount, Now, request.IsFinal));
    }

    public async Task<ApiResponse<PayoutDto>> ApproveAuditAsync(
        Guid id,
        string actorId,
        PayoutDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var payout = await payouts.GetByIdAsync(id, cancellationToken);
        if (payout is null)
        {
            return ApiResponse<PayoutDto>.Fail("Payout not found.");
        }

        // Auditor checklist: the case is still eligible, the amount is within the ceiling,
        // and no payout was executed for this case inside the minimum period.
        var amountError = ValidateAmount(payout.Amount);
        if (amountError is not null)
        {
            return ApiResponse<PayoutDto>.Fail(amountError);
        }

        var caseCheck = await CheckCaseAsync(payout.CaseId, cancellationToken);
        if (caseCheck is not null)
        {
            return ApiResponse<PayoutDto>.Fail(caseCheck);
        }

        if (await scores.GetLatestByCaseAsync(payout.CaseId, cancellationToken) is null)
        {
            return ApiResponse<PayoutDto>.Fail(
                "The case has no score yet. Scoring is required before a payout can be approved.");
        }

        var periodError = await CheckPeriodAsync(payout.CaseId, payout.Id, cancellationToken);
        if (periodError is not null)
        {
            return ApiResponse<PayoutDto>.Fail(periodError);
        }

        return await TransitionAsync(payout, cancellationToken, current =>
            current.ApproveAudit(actorId, request.Comment, Now));
    }

    public Task<ApiResponse<PayoutDto>> ReturnAuditAsync(
        Guid id,
        string actorId,
        PayoutDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        TransitionAsync(id, cancellationToken, payout =>
            payout.ReturnToManager(actorId, request.Comment, Now));

    public async Task<ApiResponse<PayoutDto>> ReconcileClosureAsync(
        Guid id,
        string actorId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return ApiResponse<PayoutDto>.Fail("User identifier is required.");
        }

        var payout = await payouts.GetByIdAsync(id, cancellationToken);
        if (payout is null)
        {
            return ApiResponse<PayoutDto>.Fail("Payout not found.");
        }

        if (payout.Status != PayoutStatus.Executed || !payout.IsFinal)
        {
            return ApiResponse<PayoutDto>.Fail("Only an executed final payout needs closure reconciliation.");
        }

        if (!payout.RequiresReconciliation)
        {
            return ApiResponse<PayoutDto>.Ok(ToDto(payout));
        }

        // Only the closure step is retried. The executed transfer and its ledger entry are never
        // repeated or reversed here.
        var closed = await caseService.CloseAfterFinalPayoutAsync(payout.CaseId, actorId, cancellationToken);
        payout = await payouts.GetByIdAsync(id, cancellationToken) ?? payout;

        if (!closed.Succeeded)
        {
            payout.MarkReconciliationRequired(
                closed.Message ?? "Closing the case after the final payout failed.",
                Now);
            await payouts.SaveChangesAsync(cancellationToken);
            return new ApiResponse<PayoutDto>
            {
                Succeeded = false,
                Data = ToDto(payout),
                Message = closed.Message
            };
        }

        payout.ClearReconciliation();
        await payouts.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayoutDto>.Ok(ToDto(payout));
    }

    public async Task<ApiResponse<PayoutDto>> ExecuteAsync(
        Guid id,
        string actorId,
        ExecutePayoutRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Balance check, status change and ledger entry run in one serializable transaction,
            // so two payouts cannot both pass the balance check.
            var outcome = await payouts.InSerializableTransactionAsync(
                () => ExecuteCoreAsync(id, actorId, request, cancellationToken),
                cancellationToken);

            if (!outcome.Succeeded)
            {
                return outcome;
            }

            if (notifications is not null)
            {
                await notifications.PayoutExecutedAsync(outcome.Data!.Id, cancellationToken);
            }

            if (outcome.Data is not { IsFinal: true })
            {
                return outcome;
            }

            // The final payout closes the case. The transfer already happened, so a failed close
            // never undoes the execution; the payout is flagged for reconciliation instead and
            // is never executed again.
            var closed = await caseService.CloseAfterFinalPayoutAsync(outcome.Data.CaseId, actorId, cancellationToken);
            if (closed.Succeeded)
            {
                return outcome;
            }

            var payout = await payouts.GetByIdAsync(outcome.Data.Id, cancellationToken);
            if (payout is not null)
            {
                payout.MarkReconciliationRequired(
                    closed.Message ?? "Closing the case after the final payout failed.",
                    Now);
                await payouts.SaveChangesAsync(cancellationToken);
            }

            return new ApiResponse<PayoutDto>
            {
                Succeeded = true,
                Data = payout is null ? outcome.Data : ToDto(payout),
                Message = $"Payout executed, but the case could not be closed: {closed.Message} Reconciliation is required."
            };
        }
        catch (PayoutConcurrencyException exception)
        {
            return ApiResponse<PayoutDto>.Fail(exception.Message);
        }
    }

    private async Task<ApiResponse<PayoutDto>> ExecuteCoreAsync(
        Guid id,
        string actorId,
        ExecutePayoutRequest request,
        CancellationToken cancellationToken)
    {
        var payout = await payouts.GetByIdAsync(id, cancellationToken);
        if (payout is null)
        {
            return ApiResponse<PayoutDto>.Fail("Payout not found.");
        }

        if (payout.Status == PayoutStatus.Executed && payout.IsFinal)
        {
            return ApiResponse<PayoutDto>.Ok(ToDto(payout));
        }

        if (payout.Status == PayoutStatus.AuditApproved)
        {
            var balance = await payouts.GetAvailableBalanceAsync(cancellationToken);
            if (balance < payout.Amount)
            {
                return ApiResponse<PayoutDto>.Fail("Insufficient available funds for this payout.");
            }
        }

        try
        {
            var approval = payout.Execute(actorId, request.Reference, Now);
            await payouts.AddApprovalAsync(approval, cancellationToken);

            // A successful transfer consumes the allocation amounts that funded it, so the money
            // can never be released by a later refund or withdrawal, or allocated again.
            var sources = await payouts.GetAllocationSourcesAsync(payout.Id, cancellationToken);
            if (sources.Count > 0)
            {
                await payouts.AddAllocationConsumptionsAsync(
                    sources.Select(source => new AllocationConsumption
                    {
                        Id = Guid.NewGuid(),
                        AllocationId = source.AllocationId,
                        Type = AllocationConsumptionType.Payout,
                        PayoutId = payout.Id,
                        Amount = source.Amount,
                        ConsumedAt = Now
                    }).ToList(),
                    cancellationToken);
            }

            // Written in the same save as the status change, so both succeed or neither does.
            var ledger = LedgerEntry.Create(LedgerEntryType.Payout, payout.Amount, null, null, payout.Id, Now);
            await payouts.AddLedgerEntryAsync(ledger, cancellationToken);

            await payouts.SaveChangesAsync(cancellationToken);
            return ApiResponse<PayoutDto>.Ok(ToDto(payout));
        }
        catch (PayoutRuleViolationException exception)
        {
            return ApiResponse<PayoutDto>.Fail(exception.Message);
        }
    }

    public Task<ApiResponse<PayoutDto>> MarkFailedAsync(
        Guid id,
        string actorId,
        CancellationToken cancellationToken = default) =>
        TransitionAsync(id, cancellationToken, payout =>
        {
            payout.MarkFailed(actorId);
            return null;
        });

    public Task<ApiResponse<PayoutDto>> RetryAsync(
        Guid id,
        string actorId,
        CancellationToken cancellationToken = default) =>
        TransitionAsync(id, cancellationToken, payout =>
        {
            payout.Retry(actorId);
            return null;
        });

    private async Task<ApiResponse<PayoutDto>> TransitionAsync(
        Guid id,
        CancellationToken cancellationToken,
        Func<Payout, PayoutApproval?> transition)
    {
        var payout = await payouts.GetByIdAsync(id, cancellationToken);
        if (payout is null)
        {
            return ApiResponse<PayoutDto>.Fail("Payout not found.");
        }

        return await TransitionAsync(payout, cancellationToken, transition);
    }

    private async Task<ApiResponse<PayoutDto>> TransitionAsync(
        Payout payout,
        CancellationToken cancellationToken,
        Func<Payout, PayoutApproval?> transition)
    {
        try
        {
            var approval = transition(payout);
            if (approval is not null)
            {
                await payouts.AddApprovalAsync(approval, cancellationToken);
            }

            await payouts.SaveChangesAsync(cancellationToken);
            return ApiResponse<PayoutDto>.Ok(ToDto(payout));
        }
        catch (PayoutRuleViolationException exception)
        {
            return ApiResponse<PayoutDto>.Fail(exception.Message);
        }
        catch (PayoutConcurrencyException exception)
        {
            return ApiResponse<PayoutDto>.Fail(exception.Message);
        }
    }

    private string? ValidateAmount(decimal amount)
    {
        if (amount <= 0)
        {
            return "The payout amount must be greater than zero.";
        }

        return amount > options.MaxAmount
            ? $"The payout amount cannot exceed {options.MaxAmount:0.##} EGP."
            : null;
    }

    /// <summary>Returns an error message, or null when the case may receive a payout.</summary>
    private async Task<string?> CheckCaseAsync(Guid caseId, CancellationToken cancellationToken)
    {
        var caseEntity = await cases.GetByIdAsync(caseId, true, cancellationToken);
        if (caseEntity is null || caseEntity.IsDeleted)
        {
            return "Case not found.";
        }

        var latestEligibility = caseEntity.Approvals
            .Where(approval => approval.Step == CaseApprovalStep.Eligibility)
            .OrderByDescending(approval => approval.DecidedAt)
            .FirstOrDefault();

        var eligible = caseEntity.Status == CaseStatus.Verified &&
                       latestEligibility?.Decision == CaseApprovalDecision.Approved;

        return eligible
            ? null
            : "Only a Verified case with an approved eligibility decision can receive a payout.";
    }

    private async Task<string?> CheckPeriodAsync(
        Guid caseId,
        Guid? excludedPayoutId,
        CancellationToken cancellationToken)
    {
        var last = await payouts.GetLastExecutedAtAsync(caseId, excludedPayoutId, cancellationToken);
        if (last is null)
        {
            return null;
        }

        var nextAllowed = last.Value.AddDays(options.MinDaysBetweenPayouts);
        return Now < nextAllowed
            ? $"The next payout for this case is allowed on or after {nextAllowed:yyyy-MM-dd}."
            : null;
    }

    private static bool TryParseMethod(string value, out PayoutMethod method) =>
        TryParseEnum(value, out method);

    // Rejects numeric strings so "1" cannot be read as an enum member.
    private static bool TryParseEnum<T>(string value, out T result) where T : struct, Enum
    {
        result = default;
        return !int.TryParse(value, out _) &&
               Enum.TryParse(value, true, out result) &&
               Enum.IsDefined(result);
    }

    private static PayoutDto ToDto(Payout payout) => new(
        payout.Id,
        payout.CaseId,
        payout.Amount,
        payout.Status.ToString(),
        payout.Method.ToString(),
        payout.Reference,
        payout.IsFinal,
        payout.CreatedAt,
        payout.ExecutedAt,
        payout.RequiresReconciliation,
        payout.ReconciliationReason,
        payout.ReconciliationRequiredAt,
        payout.Approvals
            .OrderBy(approval => approval.DecidedAt)
            .Select(approval => new PayoutApprovalDto(
                approval.Id,
                approval.Step.ToString(),
                approval.ActorId,
                approval.Decision.ToString(),
                approval.Comment,
                approval.DecidedAt))
            .ToList());
}
