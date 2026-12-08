using SANAD.Application.Features.Allocations;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;

namespace SANAD.UnitTests.Fakes;

internal sealed class FakeAllocationRepository : IAllocationRepository
{
    public List<UnallocatedDonation> Donations { get; } = [];

    public List<OpenNeed> Needs { get; } = [];

    public List<PayoutFundingRequest> PayoutRequests { get; } = [];

    public List<DonationAllocation> Allocations { get; } = [];

    public List<LedgerEntry> Ledger { get; } = [];

    public List<SpecificNeed> SpecificNeeds { get; } = [];

    public List<SpecificNeedPurchase> NeedPurchases { get; } = [];

    public List<AllocationConsumption> AllocationConsumptions { get; } = [];

    public int SaveCount { get; private set; }

    public Task<IReadOnlyList<UnallocatedDonation>> GetUnallocatedDonationsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<UnallocatedDonation>>(Donations.Where(item => item.Remaining > 0).ToList());

    public Task<IReadOnlyList<OpenNeed>> GetOpenNeedsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OpenNeed>>(Needs.Where(item => item.Remaining > 0).ToList());

    public Task<IReadOnlyList<PayoutFundingRequest>> GetPayoutFundingRequestsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PayoutFundingRequest>>(PayoutRequests.ToList());

    public Task<IReadOnlyList<DonationAllocation>> GetAsync(
        Guid? caseId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<DonationAllocation> query = Allocations;
        if (caseId.HasValue)
        {
            query = query.Where(item => item.CaseId == caseId.Value);
        }

        return Task.FromResult<IReadOnlyList<DonationAllocation>>(
            query.Skip((page - 1) * pageSize).Take(pageSize).ToList());
    }

    public Task<IReadOnlyList<DonationAllocation>> ApplyAsync(
        IReadOnlyList<PlannedAllocation> plan,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        var created = new List<DonationAllocation>();

        foreach (var item in plan)
        {
            var allocation = new DonationAllocation
            {
                Id = Guid.NewGuid(),
                DonationId = item.DonationId,
                CaseId = item.CaseId,
                NeedId = item.NeedId,
                Amount = item.Amount,
                AllocatedAt = now
            };

            Allocations.Add(allocation);
            created.Add(allocation);
            Ledger.Add(LedgerEntry.Create(LedgerEntryType.Allocation, item.Amount, null, allocation.Id, null, now));

            var donationIndex = Donations.FindIndex(donation => donation.DonationId == item.DonationId);
            if (donationIndex >= 0)
            {
                Donations[donationIndex] = Donations[donationIndex] with { Remaining = Donations[donationIndex].Remaining - item.Amount };
            }

            if (item.NeedId.HasValue)
            {
                var needIndex = Needs.FindIndex(need => need.NeedId == item.NeedId.Value);
                if (needIndex >= 0)
                {
                    Needs[needIndex] = Needs[needIndex] with { Remaining = Needs[needIndex].Remaining - item.Amount };
                }
            }
        }

        return Task.FromResult<IReadOnlyList<DonationAllocation>>(created);
    }

    public Task<SpecificNeed?> GetSpecificNeedAsync(Guid needId, CancellationToken cancellationToken = default) =>
        Task.FromResult(SpecificNeeds.FirstOrDefault(item => item.Id == needId));

    public Task<IReadOnlyList<AvailableAllocationBalance>> GetAvailableNeedAllocationsAsync(
        Guid caseId,
        Guid needId,
        Guid? excludePurchaseId = null,
        CancellationToken cancellationToken = default)
    {
        var excluded = AllocationConsumptions
            .Where(item => item.Type == AllocationConsumptionType.SpecificNeedPurchase
                && (!excludePurchaseId.HasValue || item.SpecificNeedPurchaseId != excludePurchaseId.Value))
            .GroupBy(item => item.AllocationId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

        var result = Allocations
            .Where(item => item.CaseId == caseId && item.NeedId == needId)
            .Select(item => new AvailableAllocationBalance(
                item.Id,
                item.Amount - excluded.GetValueOrDefault(item.Id, 0m),
                item.AllocatedAt))
            .Where(item => item.RemainingAmount > 0m)
            .OrderBy(item => item.AllocatedAt)
            .ThenBy(item => item.AllocationId)
            .ToList();

        return Task.FromResult<IReadOnlyList<AvailableAllocationBalance>>(result);
    }

    public Task AddNeedPurchaseAsync(SpecificNeedPurchase purchase, CancellationToken cancellationToken = default)
    {
        NeedPurchases.Add(purchase);
        return Task.CompletedTask;
    }

    public Task<SpecificNeedPurchase?> GetNeedPurchaseAsync(Guid purchaseId, CancellationToken cancellationToken = default) =>
        Task.FromResult(NeedPurchases.FirstOrDefault(item => item.Id == purchaseId));

    public Task<decimal> GetCompletedNeedPurchaseAmountAsync(Guid needId, CancellationToken cancellationToken = default)
    {
        var total = NeedPurchases
            .Where(item => item.NeedId == needId && item.Status == SpecificNeedPurchaseStatus.Purchased)
            .Sum(item => item.Amount);
        return Task.FromResult(total);
    }

    public Task AddAllocationConsumptionsAsync(
        IReadOnlyCollection<AllocationConsumption> consumptions,
        CancellationToken cancellationToken = default)
    {
        AllocationConsumptions.AddRange(consumptions);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.CompletedTask;
    }

    public Task<T> InSerializableTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default) =>
        work();
}
