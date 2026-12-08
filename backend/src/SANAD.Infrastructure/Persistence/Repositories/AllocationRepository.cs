using System.Data;
using Microsoft.EntityFrameworkCore;
using SANAD.Application.Features.Allocations;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;

namespace SANAD.Infrastructure.Persistence.Repositories;

public sealed class AllocationRepository(AppDbContext context) : IAllocationRepository
{
    public async Task<IReadOnlyList<UnallocatedDonation>> GetUnallocatedDonationsAsync(
        CancellationToken cancellationToken = default)
    {
        var donations = await context.Donations
            .AsNoTracking()
            .Where(donation => donation.Status == DonationStatus.Succeeded)
            .Select(donation => new
            {
                donation.Id,
                donation.CategoryId,
                donation.Amount,
                donation.FeeAmount,
                donation.ConfirmedAt,
                donation.CreatedAt
            })
            .ToListAsync(cancellationToken);

        if (donations.Count == 0)
        {
            return [];
        }

        var allocated = await context.DonationAllocations
            .AsNoTracking()
            .GroupBy(allocation => allocation.DonationId)
            .Select(group => new { DonationId = group.Key, Total = group.Sum(allocation => allocation.Amount) })
            .ToDictionaryAsync(item => item.DonationId, item => item.Total, cancellationToken);
        var released = await context.AllocationReleases
            .AsNoTracking()
            .Join(
                context.DonationAllocations.AsNoTracking(),
                release => release.AllocationId,
                allocation => allocation.Id,
                (release, allocation) => new { allocation.DonationId, release.Amount })
            .GroupBy(item => item.DonationId)
            .Select(group => new { DonationId = group.Key, Total = group.Sum(item => item.Amount) })
            .ToDictionaryAsync(item => item.DonationId, item => item.Total, cancellationToken);

        var categories = await context.DonationCategories
            .AsNoTracking()
            .ToDictionaryAsync(category => category.Id, category => category.Name, cancellationToken);

        return donations
            .Select(donation => new UnallocatedDonation(
                donation.Id,
                donation.CategoryId is Guid categoryId && categories.TryGetValue(categoryId, out var categoryName)
                    ? categoryName
                    : DonationCategoryNames.General,
                donation.Amount - donation.FeeAmount -
                allocated.GetValueOrDefault(donation.Id) + released.GetValueOrDefault(donation.Id),
                donation.ConfirmedAt ?? donation.CreatedAt))
            .Where(donation => donation.Remaining > 0)
            .OrderBy(donation => donation.ConfirmedAt)
            .ToList();
    }

    public async Task<IReadOnlyList<PayoutFundingRequest>> GetPayoutFundingRequestsAsync(
        CancellationToken cancellationToken = default) =>
        await context.Payouts
            .AsNoTracking()
            .Where(payout =>
                payout.Status == PayoutStatus.Requested &&
                !context.PayoutAllocationSources.Any(source => source.PayoutId == payout.Id))
            .OrderBy(payout => payout.CreatedAt)
            .Select(payout => new PayoutFundingRequest(payout.Id, payout.CaseId, payout.Amount, payout.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OpenNeed>> GetOpenNeedsAsync(CancellationToken cancellationToken = default)
    {
        var needs = await context.Set<SpecificNeed>()
            .AsNoTracking()
            .Where(need => need.Status == NeedStatus.Open && need.EstimatedPrice > need.FundedAmount)
            .Select(need => new
            {
                need.Id,
                need.CaseId,
                need.Category,
                Remaining = need.EstimatedPrice - need.FundedAmount,
                need.PartialAssistanceSuitable,
                need.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Partial funding is allowed only when the Document Reviewer explicitly recorded it (FR-ALL-8).
        return needs
            .Select(need => new OpenNeed(
                need.Id,
                need.CaseId,
                need.Category,
                need.Remaining,
                need.PartialAssistanceSuitable == true,
                need.CreatedAt))
            .ToList();
    }

    public async Task<IReadOnlyList<DonationAllocation>> GetAsync(
        Guid? caseId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.DonationAllocations.AsNoTracking().AsQueryable();

        if (caseId.HasValue)
        {
            query = query.Where(allocation => allocation.CaseId == caseId.Value);
        }

        return await query
            .OrderByDescending(allocation => allocation.AllocatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DonationAllocation>> ApplyAsync(
        IReadOnlyList<PlannedAllocation> plan,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        var needIds = plan.Where(item => item.NeedId.HasValue).Select(item => item.NeedId!.Value).Distinct().ToList();
        var needs = await context.Set<SpecificNeed>()
            .Where(need => needIds.Contains(need.Id))
            .ToDictionaryAsync(need => need.Id, cancellationToken);
        var donationIds = plan.Select(item => item.DonationId).Distinct().ToList();
        var donationRows = await context.Donations
            .AsNoTracking()
            .Where(donation => donationIds.Contains(donation.Id))
            .Select(donation => new { donation.Id, donation.CategoryId })
            .ToListAsync(cancellationToken);
        var categoryNames = await context.DonationCategories
            .AsNoTracking()
            .ToDictionaryAsync(category => category.Id, category => category.Name, cancellationToken);
        // A guest donation has no category and always belongs to the general fund (FR-PAY-5).
        var donationCategories = donationRows.ToDictionary(
            donation => donation.Id,
            donation => donation.CategoryId is Guid categoryId &&
                        categoryNames.TryGetValue(categoryId, out var categoryName)
                ? categoryName
                : DonationCategoryNames.General);

        var created = new List<DonationAllocation>();

        foreach (var payoutGroup in plan.Where(item => item.PayoutId.HasValue).GroupBy(item => item.PayoutId))
        {
            var payout = await context.Payouts.FirstOrDefaultAsync(
                item => item.Id == payoutGroup.Key,
                cancellationToken);
            if (payout is null || payout.Status != PayoutStatus.Requested ||
                payoutGroup.Sum(item => item.Amount) != payout.Amount)
            {
                throw new InvalidOperationException("Payout funding must equal the requested payout amount.");
            }
        }

        foreach (var item in plan)
        {
            if (item.Amount <= 0 || !donationCategories.TryGetValue(item.DonationId, out var donationCategory))
            {
                throw new InvalidOperationException("An allocation must reference a confirmed donation and a positive amount.");
            }

            if (item.NeedId.HasValue)
            {
                var need = needs[item.NeedId.Value];
                if (need.CaseId != item.CaseId ||
                    !string.Equals(donationCategory, need.Category, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("A need allocation must use a matching-category donation for the same case.");
                }

                if (item.Amount > need.EstimatedPrice - need.FundedAmount)
                {
                    throw new InvalidOperationException("An allocation would exceed the remaining need amount.");
                }

                need.FundedAmount += item.Amount;
                if (need.FundedAmount >= need.EstimatedPrice)
                {
                    need.Status = NeedStatus.Funded;
                }
            }
            else if (!item.PayoutId.HasValue)
            {
                throw new InvalidOperationException("A case allocation must be linked to a payout request.");
            }
            else if (!string.Equals(donationCategory, DonationCategoryNames.General, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only General donations may be allocated to a case payout.");
            }

            var allocation = new DonationAllocation
            {
                Id = Guid.NewGuid(),
                DonationId = item.DonationId,
                CaseId = item.CaseId,
                NeedId = item.NeedId,
                Amount = item.Amount,
                AllocatedAt = now
            };

            context.DonationAllocations.Add(allocation);
            if (item.PayoutId.HasValue)
            {
                var payout = await context.Payouts.FirstOrDefaultAsync(
                    current => current.Id == item.PayoutId.Value &&
                               current.CaseId == item.CaseId &&
                               current.Status == PayoutStatus.Requested,
                    cancellationToken);
                if (payout is null)
                {
                    throw new InvalidOperationException("Payout funding must reference a Requested payout for the same case.");
                }

                context.PayoutAllocationSources.Add(new PayoutAllocationSource
                {
                    Id = Guid.NewGuid(),
                    PayoutId = payout.Id,
                    AllocationId = allocation.Id,
                    Amount = item.Amount
                });
            }

            context.LedgerEntries.Add(LedgerEntry.Create(
                LedgerEntryType.Allocation, item.Amount, null, allocation.Id, null, now));
            created.Add(allocation);
        }

        await context.SaveChangesAsync(cancellationToken);
        return created;
    }

    public Task<SpecificNeed?> GetSpecificNeedAsync(Guid needId, CancellationToken cancellationToken = default) =>
        context.Set<SpecificNeed>().FirstOrDefaultAsync(need => need.Id == needId, cancellationToken);

    public async Task<IReadOnlyList<AvailableAllocationBalance>> GetAvailableNeedAllocationsAsync(
        Guid caseId,
        Guid needId,
        Guid? excludedPurchaseId = null,
        CancellationToken cancellationToken = default)
    {
        var sourceAllocations = await context.DonationAllocations
            .AsNoTracking()
            .Where(allocation => allocation.CaseId == caseId && allocation.NeedId == needId)
            .Select(allocation => new { allocation.Id, allocation.Amount, allocation.AllocatedAt })
            .ToListAsync(cancellationToken);

        if (sourceAllocations.Count == 0)
        {
            return [];
        }

        var allocationIds = sourceAllocations.Select(item => item.Id).ToList();
        var consumed = await context.AllocationConsumptions
            .AsNoTracking()
            .Where(item => allocationIds.Contains(item.AllocationId))
            .GroupBy(item => item.AllocationId)
            .Select(group => new { AllocationId = group.Key, Amount = group.Sum(item => item.Amount) })
            .ToDictionaryAsync(item => item.AllocationId, item => item.Amount, cancellationToken);
        var released = await context.AllocationReleases
            .AsNoTracking()
            .Where(item => allocationIds.Contains(item.AllocationId))
            .GroupBy(item => item.AllocationId)
            .Select(group => new { AllocationId = group.Key, Amount = group.Sum(item => item.Amount) })
            .ToDictionaryAsync(item => item.AllocationId, item => item.Amount, cancellationToken);
        var payoutReserved = await (
                from source in context.PayoutAllocationSources.AsNoTracking()
                join payout in context.Payouts.AsNoTracking() on source.PayoutId equals payout.Id
                where allocationIds.Contains(source.AllocationId) &&
                      payout.Status != PayoutStatus.Executed &&
                      payout.Status != PayoutStatus.Cancelled
                group source by source.AllocationId into grouped
                select new { AllocationId = grouped.Key, Amount = grouped.Sum(source => source.Amount) })
            .ToDictionaryAsync(item => item.AllocationId, item => item.Amount, cancellationToken);
        var purchaseSources = await (
                from source in context.SpecificNeedPurchaseSources.AsNoTracking()
                join purchase in context.SpecificNeedPurchases.AsNoTracking() on source.PurchaseId equals purchase.Id
                where allocationIds.Contains(source.AllocationId) &&
                      purchase.Status == SpecificNeedPurchaseStatus.Requested &&
                      (!excludedPurchaseId.HasValue || source.PurchaseId != excludedPurchaseId.Value)
                group source by source.AllocationId into grouped
                select new { AllocationId = grouped.Key, Amount = grouped.Sum(source => source.Amount) })
            .ToDictionaryAsync(item => item.AllocationId, item => item.Amount, cancellationToken);

        return sourceAllocations
            .Select(item => new AvailableAllocationBalance(
                item.Id,
                item.Amount -
                consumed.GetValueOrDefault(item.Id) -
                released.GetValueOrDefault(item.Id) -
                payoutReserved.GetValueOrDefault(item.Id) -
                purchaseSources.GetValueOrDefault(item.Id),
                item.AllocatedAt))
            .Where(item => item.RemainingAmount > 0)
            .OrderBy(item => item.AllocatedAt)
            .ThenBy(item => item.AllocationId)
            .ToList();
    }

    public async Task AddNeedPurchaseAsync(
        SpecificNeedPurchase purchase,
        CancellationToken cancellationToken = default)
    {
        await context.SpecificNeedPurchases.AddAsync(purchase, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<SpecificNeedPurchase?> GetNeedPurchaseAsync(
        Guid purchaseId,
        CancellationToken cancellationToken = default) =>
        context.SpecificNeedPurchases
            .Include(purchase => purchase.Sources)
            .FirstOrDefaultAsync(purchase => purchase.Id == purchaseId, cancellationToken);

    public async Task<decimal> GetCompletedNeedPurchaseAmountAsync(
        Guid needId,
        CancellationToken cancellationToken = default) =>
        await context.SpecificNeedPurchases
            .AsNoTracking()
            .Where(purchase => purchase.NeedId == needId &&
                               purchase.Status == SpecificNeedPurchaseStatus.Purchased)
            .SumAsync(purchase => (decimal?)purchase.Amount, cancellationToken)
            ?? 0m;

    public async Task AddAllocationConsumptionsAsync(
        IReadOnlyCollection<AllocationConsumption> consumptions,
        CancellationToken cancellationToken = default)
    {
        await context.AllocationConsumptions.AddRangeAsync(consumptions, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public async Task<T> InSerializableTransactionAsync<T>(
        Func<Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        if (!context.Database.IsRelational())
        {
            return await work();
        }

        await using var transaction = await context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
