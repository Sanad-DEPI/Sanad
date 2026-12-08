using SANAD.Application.Features.Allocations;

namespace SANAD.UnitTests.Features.Allocations;

public class AllocationPlannerTests
{
    private static readonly DateTime Day1 = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    private static UnallocatedDonation Donation(decimal remaining, string category = "Education", int daysAfter = 0) =>
        new(Guid.NewGuid(), category, remaining, Day1.AddDays(daysAfter));

    private static PrioritizedNeed Need(
        decimal remaining,
        decimal priority,
        string category = "Education",
        bool partialAllowed = false,
        int daysAfter = 0) =>
        new(new OpenNeed(Guid.NewGuid(), Guid.NewGuid(), category, remaining, partialAllowed, Day1.AddDays(daysAfter)), priority);

    [Fact]
    public void HigherPriorityNeed_IsFundedFirst()
    {
        var donation = Donation(500m);
        var low = Need(400m, 30m);
        var high = Need(400m, 80m, partialAllowed: true);

        var plan = AllocationPlanner.Plan([donation], [low, high]);

        Assert.Equal(1, plan.Count);
        Assert.Equal(high.Need.NeedId, plan[0].NeedId);
        Assert.Equal(400m, plan[0].Amount);
    }

    [Fact]
    public void LeftoverMoney_FlowsToTheNextNeed()
    {
        var donation = Donation(500m);
        var first = Need(300m, 80m);
        var second = Need(200m, 60m);

        var plan = AllocationPlanner.Plan([donation], [second, first]);

        Assert.Equal(2, plan.Count);
        Assert.Equal(first.Need.NeedId, plan[0].NeedId);
        Assert.Equal(second.Need.NeedId, plan[1].NeedId);
        Assert.Equal(500m, plan.Sum(item => item.Amount));
    }

    [Fact]
    public void Donations_AreUsedOldestFirst()
    {
        var newer = Donation(1000m, daysAfter: 5);
        var older = Donation(1000m, daysAfter: 1);
        var need = Need(300m, 50m);

        var plan = AllocationPlanner.Plan([newer, older], [need]);

        Assert.Equal(older.DonationId, plan.Single().DonationId);
    }

    [Fact]
    public void NeverAllocatesMoreThanADonationHasOrANeedLacks()
    {
        var donations = new[] { Donation(120m), Donation(80m) };
        var needs = new[] { Need(150m, 90m, partialAllowed: true), Need(100m, 70m, partialAllowed: true) };

        var plan = AllocationPlanner.Plan(donations, needs);

        foreach (var donation in donations)
        {
            Assert.True(plan.Where(item => item.DonationId == donation.DonationId).Sum(item => item.Amount) <= donation.Remaining);
        }

        foreach (var need in needs)
        {
            Assert.True(plan.Where(item => item.NeedId == need.Need.NeedId).Sum(item => item.Amount) <= need.Need.Remaining);
        }

        Assert.Equal(200m, plan.Sum(item => item.Amount));
    }

    [Fact]
    public void NeedRequiringFullFunding_IsSkippedWhenNotCovered_AndKeepsTheMoneyForOthers()
    {
        var donation = Donation(300m);
        var mustBeFull = Need(500m, 90m, partialAllowed: false);
        var partialOk = Need(400m, 40m, partialAllowed: true);

        var plan = AllocationPlanner.Plan([donation], [mustBeFull, partialOk]);

        Assert.Equal(1, plan.Count);
        Assert.Equal(partialOk.Need.NeedId, plan[0].NeedId);
        Assert.Equal(300m, plan[0].Amount);
    }

    [Fact]
    public void NeedRequiringFullFunding_CanBeCoveredByASeveralDonations()
    {
        var donations = new[] { Donation(300m, daysAfter: 0), Donation(300m, daysAfter: 1) };
        var need = Need(500m, 90m, partialAllowed: false);

        var plan = AllocationPlanner.Plan(donations, [need]);

        Assert.Equal(2, plan.Count);
        Assert.Equal(500m, plan.Sum(item => item.Amount));
    }

    [Fact]
    public void CategoryDonation_OnlyFundsNeedsOfTheSameCategory()
    {
        var health = Donation(1000m, "Health");
        var educationNeed = Need(200m, 90m, "Education");
        var healthNeed = Need(200m, 10m, "health");

        var plan = AllocationPlanner.Plan([health], [educationNeed, healthNeed]);

        Assert.Equal(healthNeed.Need.NeedId, plan.Single().NeedId);
    }

    [Fact]
    public void GeneralDonation_CannotFundSpecificNeeds()
    {
        var plan = AllocationPlanner.Plan([Donation(1000m, "General")], [Need(200m, 50m, "Housing")]);

        Assert.Empty(plan);
    }

    [Fact]
    public void GeneralDonations_FundRequestedPayoutsByPriorityAndDonationFifo()
    {
        var old = Donation(250m, "General", daysAfter: 0);
        var newer = Donation(250m, "General", daysAfter: 1);
        var low = new PrioritizedPayoutFunding(
            new PayoutFundingRequest(Guid.NewGuid(), Guid.NewGuid(), 300m, Day1),
            20m);
        var high = new PrioritizedPayoutFunding(
            new PayoutFundingRequest(Guid.NewGuid(), Guid.NewGuid(), 200m, Day1.AddDays(1)),
            90m);

        var plan = AllocationPlanner.PlanGeneralPayouts([newer, old], [low, high]);

        Assert.Equal(3, plan.Count);
        Assert.Equal(high.Payout.PayoutId, plan[0].PayoutId);
        Assert.Equal(old.DonationId, plan[0].DonationId);
        Assert.Equal(low.Payout.PayoutId, plan[1].PayoutId);
        Assert.Equal(300m, plan.Where(item => item.PayoutId == low.Payout.PayoutId).Sum(item => item.Amount));
    }

    [Fact]
    public void EqualPriority_ServesTheOlderNeedFirst()
    {
        var donation = Donation(300m);
        var newer = Need(300m, 60m, daysAfter: 5);
        var older = Need(300m, 60m, daysAfter: 1);

        var plan = AllocationPlanner.Plan([donation], [newer, older]);

        Assert.Equal(older.Need.NeedId, plan.Single().NeedId);
    }

    /// <summary>
    /// Equal priority and equal creation time fall back to the need id, so two runs over the same
    /// data always produce the same order.
    /// </summary>
    [Fact]
    public void IdenticalPriorityAndCreatedAt_UsesTheNeedIdAsTheStableTieBreak()
    {
        var donation = Donation(100m);
        var lowerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var higherId = Guid.Parse("99999999-9999-9999-9999-999999999999");
        var first = new PrioritizedNeed(
            new OpenNeed(higherId, Guid.NewGuid(), "Education", 100m, false, Day1), 60m);
        var second = new PrioritizedNeed(
            new OpenNeed(lowerId, Guid.NewGuid(), "Education", 100m, false, Day1), 60m);

        var plan = AllocationPlanner.Plan([donation], [first, second]);

        Assert.Equal(lowerId, plan.Single().NeedId);
    }

    [Fact]
    public void NothingToAllocate_ReturnsAnEmptyPlan()
    {
        Assert.Equal(0, AllocationPlanner.Plan([], [Need(100m, 50m)]).Count);
        Assert.Equal(0, AllocationPlanner.Plan([Donation(100m)], []).Count);
        Assert.Equal(0, AllocationPlanner.Plan([Donation(0m)], [Need(100m, 50m)]).Count);
    }
}
