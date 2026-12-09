using SANAD.Application.Common;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Module5;
using SANAD.Application.Features.Scoring;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;

namespace SANAD.Application.Features.Allocations;

public sealed class AllocationService(
    IAllocationRepository allocations,
    ICaseRepository cases,
    IScoreResultRepository scores,
    TimeProvider timeProvider,
    IBusinessNotificationPublisher? notifications = null) : IAllocationService
{
    public async Task<ApiResponse<AllocationRunResultDto>> RunAsync(CancellationToken cancellationToken = default)
    {
        // Reading donations and needs and saving the result happen in one transaction, so two runs
        // cannot allocate the same money or fund the same need twice.
        var result = await allocations.InSerializableTransactionAsync(
            () => RunCoreAsync(cancellationToken),
            cancellationToken);

        if (result.Succeeded && notifications is not null && result.Data is { Allocations.Count: > 0 })
        {
            var needIds = result.Data.Allocations
                .Where(item => item.NeedId.HasValue)
                .Select(item => item.NeedId!.Value)
                .Distinct()
                .ToList();

            if (needIds.Count > 0)
            {
                await notifications.NeedsFundedAsync(needIds, cancellationToken);
            }
        }

        return result;
    }

    public async Task<ApiResponse<IReadOnlyList<AllocationDto>>> GetAsync(
        Guid? caseId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var items = await allocations.GetAsync(caseId, page, pageSize, cancellationToken);
        return ApiResponse<IReadOnlyList<AllocationDto>>.Ok(items.Select(ToDto).ToList());
    }

    public Task<ApiResponse<NeedPurchaseDto>> RequestNeedPurchaseAsync(
        Guid needId,
        string actorId,
        IReadOnlyCollection<string> roles,
        CreateNeedPurchaseRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!roles.Contains(AppRoles.Manager))
        {
            return Task.FromResult(ApiResponse<NeedPurchaseDto>.Fail("Only the Manager can request a specific-need purchase."));
        }

        if (string.IsNullOrWhiteSpace(actorId))
        {
            return Task.FromResult(ApiResponse<NeedPurchaseDto>.Fail("User identifier is required."));
        }

        if (request.Amount <= 0m || decimal.Round(request.Amount, 2) != request.Amount)
        {
            return Task.FromResult(ApiResponse<NeedPurchaseDto>.Fail("Purchase amount must be positive and have at most two decimal places."));
        }

        return allocations.InSerializableTransactionAsync(async () =>
        {
            var need = await allocations.GetSpecificNeedAsync(needId, cancellationToken);
            if (need is null || need.IsDeleted)
            {
                return ApiResponse<NeedPurchaseDto>.Fail("Specific need not found.");
            }

            if (need.Status is not (NeedStatus.Funded or NeedStatus.Purchased))
            {
                return ApiResponse<NeedPurchaseDto>.Fail("Only funded specific needs can be purchased.");
            }

            var balances = await allocations.GetAvailableNeedAllocationsAsync(
                need.CaseId,
                need.Id,
                cancellationToken: cancellationToken);
            if (balances.Sum(balance => balance.RemainingAmount) < request.Amount)
            {
                return ApiResponse<NeedPurchaseDto>.Fail("Insufficient unconsumed allocation for this specific need.");
            }

            var selected = SelectPurchaseSources(request, balances);
            if (selected is null)
            {
                return ApiResponse<NeedPurchaseDto>.Fail("Purchase sources must be unique, available, and equal the purchase amount.");
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var purchase = new SpecificNeedPurchase
            {
                Id = Guid.NewGuid(),
                CaseId = need.CaseId,
                NeedId = need.Id,
                Amount = request.Amount,
                Status = SpecificNeedPurchaseStatus.Requested,
                RequestedById = actorId,
                RequestedAt = now,
                Sources = selected.Select(source => new SpecificNeedPurchaseSource
                {
                    Id = Guid.NewGuid(),
                    AllocationId = source.AllocationId,
                    Amount = source.Amount
                }).ToList()
            };

            await allocations.AddNeedPurchaseAsync(purchase, cancellationToken);
            return ApiResponse<NeedPurchaseDto>.Ok(ToDto(purchase));
        }, cancellationToken);
    }

    public Task<ApiResponse<NeedPurchaseDto>> CompleteNeedPurchaseAsync(
        Guid purchaseId,
        string actorId,
        IReadOnlyCollection<string> roles,
        string reference,
        CancellationToken cancellationToken = default)
    {
        if (!roles.Contains(AppRoles.Treasurer))
        {
            return Task.FromResult(ApiResponse<NeedPurchaseDto>.Fail("Only the Treasurer can record purchase completion."));
        }

        if (string.IsNullOrWhiteSpace(actorId) || string.IsNullOrWhiteSpace(reference))
        {
            return Task.FromResult(ApiResponse<NeedPurchaseDto>.Fail("User identifier and purchase reference are required."));
        }

        return allocations.InSerializableTransactionAsync(async () =>
        {
            var purchase = await allocations.GetNeedPurchaseAsync(purchaseId, cancellationToken);
            if (purchase is null)
            {
                return ApiResponse<NeedPurchaseDto>.Fail("Purchase request not found.");
            }

            if (purchase.Status != SpecificNeedPurchaseStatus.Requested)
            {
                return ApiResponse<NeedPurchaseDto>.Fail("Only a requested purchase can be completed.");
            }

            var need = await allocations.GetSpecificNeedAsync(purchase.NeedId, cancellationToken);
            if (need is null || need.IsDeleted || need.CaseId != purchase.CaseId)
            {
                return ApiResponse<NeedPurchaseDto>.Fail("The purchase no longer references an active matching need.");
            }

            var balances = await allocations.GetAvailableNeedAllocationsAsync(
                purchase.CaseId,
                purchase.NeedId,
                purchase.Id,
                cancellationToken);
            var available = balances.ToDictionary(balance => balance.AllocationId, balance => balance.RemainingAmount);
            if (purchase.Sources.Count == 0 ||
                purchase.Sources.Any(source =>
                    !available.TryGetValue(source.AllocationId, out var remaining) ||
                    source.Amount > remaining) ||
                purchase.Sources.Sum(source => source.Amount) != purchase.Amount)
            {
                return ApiResponse<NeedPurchaseDto>.Fail("The purchase's allocation sources are no longer available.");
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            purchase.MarkPurchased(actorId, reference, now);
            var alreadyPurchased = await allocations.GetCompletedNeedPurchaseAmountAsync(need.Id, cancellationToken);
            need.Status = alreadyPurchased + purchase.Amount >= need.FundedAmount
                ? NeedStatus.Purchased
                : NeedStatus.Funded;

            await allocations.AddAllocationConsumptionsAsync(
                purchase.Sources.Select(source => new AllocationConsumption
                {
                    Id = Guid.NewGuid(),
                    AllocationId = source.AllocationId,
                    Type = AllocationConsumptionType.SpecificNeedPurchase,
                    SpecificNeedPurchaseId = purchase.Id,
                    Amount = source.Amount,
                    ConsumedAt = now
                }).ToList(),
                cancellationToken);

            return ApiResponse<NeedPurchaseDto>.Ok(ToDto(purchase));
        }, cancellationToken);
    }

    private async Task<ApiResponse<AllocationRunResultDto>> RunCoreAsync(CancellationToken cancellationToken)
    {
        var donations = await allocations.GetUnallocatedDonationsAsync(cancellationToken);
        if (donations.Count == 0)
        {
            return ApiResponse<AllocationRunResultDto>.Ok(Empty());
        }

        var needs = await allocations.GetOpenNeedsAsync(cancellationToken);
        var prioritized = new List<PrioritizedNeed>();

        foreach (var group in needs.GroupBy(need => need.CaseId))
        {
            var priority = await GetPriorityAsync(group.Key, cancellationToken);
            if (priority is null)
            {
                continue;
            }

            prioritized.AddRange(group.Select(need => new PrioritizedNeed(need, priority.Value)));
        }

        var prioritizedPayouts = new List<PrioritizedPayoutFunding>();
        var payoutRequests = await allocations.GetPayoutFundingRequestsAsync(cancellationToken);
        foreach (var payout in payoutRequests)
        {
            var priority = await GetPriorityAsync(payout.CaseId, cancellationToken);
            if (priority is not null)
            {
                prioritizedPayouts.Add(new PrioritizedPayoutFunding(payout, priority.Value));
            }
        }

        var plan = AllocationPlanner
            .Plan(donations, prioritized)
            .Concat(AllocationPlanner.PlanGeneralPayouts(donations, prioritizedPayouts))
            .ToList();
        if (plan.Count == 0)
        {
            return ApiResponse<AllocationRunResultDto>.Ok(Empty());
        }

        var created = await allocations.ApplyAsync(plan, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        return ApiResponse<AllocationRunResultDto>.Ok(new AllocationRunResultDto(
            created.Count,
            created.Sum(item => item.Amount),
            created.Select(ToDto).ToList()));
    }

    /// <summary>
    /// The case's latest PriorityScore, or null when the case cannot receive allocations: it must be
    /// Verified, have an approved eligibility decision and have a score.
    /// </summary>
    private async Task<decimal?> GetPriorityAsync(Guid caseId, CancellationToken cancellationToken)
    {
        var caseEntity = await cases.GetByIdAsync(caseId, true, cancellationToken);
        if (caseEntity is null || caseEntity.IsDeleted || caseEntity.Status != CaseStatus.Verified)
        {
            return null;
        }

        var eligibility = caseEntity.Approvals
            .Where(approval => approval.Step == CaseApprovalStep.Eligibility)
            .OrderByDescending(approval => approval.DecidedAt)
            .FirstOrDefault();

        if (eligibility?.Decision != CaseApprovalDecision.Approved)
        {
            return null;
        }

        var score = await scores.GetLatestByCaseAsync(caseId, cancellationToken);
        return score?.PriorityScore;
    }

    private static AllocationRunResultDto Empty() => new(0, 0m, []);

    private static NeedPurchaseDto ToDto(SpecificNeedPurchase purchase) => new(
        purchase.Id,
        purchase.CaseId,
        purchase.NeedId,
        purchase.Amount,
        purchase.Status.ToString(),
        purchase.RequestedAt,
        purchase.PurchasedAt,
        purchase.Reference);

    private static List<NeedPurchaseSourceRequest>? SelectPurchaseSources(
        CreateNeedPurchaseRequest request,
        IReadOnlyList<AvailableAllocationBalance> balances)
    {
        if (request.Sources is { Count: > 0 })
        {
            if (request.Sources.Any(source => source.AllocationId == Guid.Empty || source.Amount <= 0m) ||
                request.Sources.Select(source => source.AllocationId).Distinct().Count() != request.Sources.Count ||
                request.Sources.Sum(source => source.Amount) != request.Amount)
            {
                return null;
            }

            var available = balances.ToDictionary(balance => balance.AllocationId, balance => balance.RemainingAmount);
            return request.Sources.All(source =>
                    available.TryGetValue(source.AllocationId, out var remaining) && source.Amount <= remaining)
                ? request.Sources.ToList()
                : null;
        }

        var remainingAmount = request.Amount;
        var selected = new List<NeedPurchaseSourceRequest>();
        foreach (var balance in balances)
        {
            var amount = Math.Min(remainingAmount, balance.RemainingAmount);
            if (amount <= 0m)
            {
                continue;
            }

            selected.Add(new NeedPurchaseSourceRequest { AllocationId = balance.AllocationId, Amount = amount });
            remainingAmount -= amount;
            if (remainingAmount == 0m)
            {
                return selected;
            }
        }

        return null;
    }

    private static AllocationDto ToDto(DonationAllocation allocation) => new(
        allocation.Id,
        allocation.DonationId,
        allocation.CaseId,
        allocation.NeedId,
        allocation.Amount,
        allocation.AllocatedAt);
}
