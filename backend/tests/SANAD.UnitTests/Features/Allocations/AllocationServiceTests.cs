using SANAD.Application.Features.Allocations;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Allocations;

public class AllocationServiceTests
{
    private readonly FakeAllocationRepository _allocations = new();
    private readonly FakeCaseRepository _cases = new();
    private readonly FakeScoreResultRepository _scores = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero));
    private readonly AllocationService _service;

    public AllocationServiceTests()
    {
        _service = new AllocationService(_allocations, _cases, _scores, _time);
    }

    private Guid SeedCase(
        decimal? priority = 60m,
        string status = CaseStatus.Verified,
        bool eligibilityApproved = true)
    {
        var caseEntity = new Case { Id = Guid.NewGuid(), CreatedByUserId = "officer", Status = status };
        if (eligibilityApproved)
        {
            caseEntity.Approvals.Add(new CaseApproval
            {
                Id = Guid.NewGuid(),
                CaseId = caseEntity.Id,
                ActorId = "manager",
                Step = CaseApprovalStep.Eligibility,
                Decision = CaseApprovalDecision.Approved,
                DecidedAt = _time.GetUtcNow().UtcDateTime
            });
        }

        _cases.Cases.Add(caseEntity);

        if (priority.HasValue)
        {
            _scores.Results.Add(new ScoreResult
            {
                Id = Guid.NewGuid(),
                CaseId = caseEntity.Id,
                PriorityScore = priority.Value,
                PriorityBand = "High",
                CalculatedAt = _time.GetUtcNow().UtcDateTime
            });
        }

        return caseEntity.Id;
    }

    private Guid SeedNeed(Guid caseId, decimal remaining, string category = "Education", bool partial = false)
    {
        var need = new OpenNeed(Guid.NewGuid(), caseId, category, remaining, partial, _time.GetUtcNow().UtcDateTime);
        _allocations.Needs.Add(need);
        return need.NeedId;
    }

    private Guid SeedDonation(decimal remaining, string category = "Education")
    {
        var donation = new UnallocatedDonation(Guid.NewGuid(), category, remaining, _time.GetUtcNow().UtcDateTime);
        _allocations.Donations.Add(donation);
        return donation.DonationId;
    }

    [Fact]
    public async Task Run_AllocatesToAnEligibleScoredCase_AndWritesAnAllocationLedgerEntry()
    {
        var caseId = SeedCase();
        var needId = SeedNeed(caseId, 400m);
        var donationId = SeedDonation(1000m);

        var result = await _service.RunAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Data!.AllocationsCreated);
        Assert.Equal(400m, result.Data.TotalAllocated);
        var allocation = _allocations.Allocations.Single();
        Assert.Equal(donationId, allocation.DonationId);
        Assert.Equal(caseId, allocation.CaseId);
        Assert.Equal(needId, allocation.NeedId);
        var entry = _allocations.Ledger.Single();
        Assert.Equal(LedgerEntryType.Allocation, entry.EntryType);
        Assert.Equal(allocation.Id, entry.AllocationId);
    }

    [Fact]
    public async Task Run_SkipsCasesThatCannotReceiveAllocations()
    {
        SeedNeed(SeedCase(status: CaseStatus.PendingReview), 100m);
        SeedNeed(SeedCase(eligibilityApproved: false), 100m);
        SeedNeed(SeedCase(priority: null), 100m);
        SeedNeed(Guid.NewGuid(), 100m);
        SeedDonation(1000m);

        var result = await _service.RunAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(0, result.Data!.AllocationsCreated);
        Assert.Equal(0, _allocations.Allocations.Count);
    }

    [Fact]
    public async Task Run_WithoutDonations_DoesNothing()
    {
        SeedNeed(SeedCase(), 100m);

        var result = await _service.RunAsync();

        Assert.Equal(0, result.Data!.AllocationsCreated);
    }

    [Fact]
    public async Task Run_ServesTheHigherPriorityCaseFirstWhenMoneyIsLimited()
    {
        var lowCase = SeedCase(priority: 30m);
        var highCase = SeedCase(priority: 90m);
        SeedNeed(lowCase, 500m, partial: true);
        var highNeed = SeedNeed(highCase, 500m, partial: true);
        SeedDonation(500m);

        await _service.RunAsync();

        var allocation = _allocations.Allocations.Single();
        Assert.Equal(highNeed, allocation.NeedId);
        Assert.Equal(500m, allocation.Amount);
    }

    [Fact]
    public async Task Run_FundsRequestedPayoutsByCasePriorityUsingGeneralDonations()
    {
        var lowCase = SeedCase(priority: 20m);
        var highCase = SeedCase(priority: 90m);
        var highPayoutId = Guid.NewGuid();
        _allocations.PayoutRequests.Add(new PayoutFundingRequest(
            highPayoutId,
            highCase,
            200m,
            _time.GetUtcNow().UtcDateTime));
        _allocations.PayoutRequests.Add(new PayoutFundingRequest(
            Guid.NewGuid(),
            lowCase,
            300m,
            _time.GetUtcNow().UtcDateTime.AddDays(1)));
        SeedDonation(500m, "General");

        var result = await _service.RunAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Data!.AllocationsCreated);
        Assert.All(result.Data.Allocations, allocation => Assert.Null(allocation.NeedId));
        Assert.Equal(highCase, result.Data.Allocations[0].CaseId);
    }

    [Fact]
    public async Task Run_Twice_DoesNotAllocateTheSameMoneyAgain()
    {
        var caseId = SeedCase();
        SeedNeed(caseId, 400m);
        SeedDonation(1000m);

        await _service.RunAsync();
        var second = await _service.RunAsync();

        Assert.Equal(0, second.Data!.AllocationsCreated);
        Assert.Equal(1, _allocations.Allocations.Count);
    }

    [Fact]
    public async Task Get_ReturnsAllocationsForACase()
    {
        var caseId = SeedCase();
        SeedNeed(caseId, 400m);
        SeedDonation(1000m);
        await _service.RunAsync();

        var result = await _service.GetAsync(caseId, 1, 20);

        Assert.Equal(1, result.Data!.Count);
        Assert.Equal(caseId, result.Data[0].CaseId);
    }
}
