using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Reports;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public sealed class ReportsEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string Url = "/api/reports/dashboard";

    [Fact]
    public async Task Dashboard_ReflectsPersistedData()
    {
        var token = await ManagerTokenAsync();
        var before = await ReadDashboardAsync(token);

        var seeded = await SeedOperationalDataAsync(amount: 500m, allocated: 200m, payout: 250m);

        var after = await ReadDashboardAsync(token);

        Assert.Equal(before.TotalCases + 1, after.TotalCases);
        Assert.Equal(
            CaseCount(before, CaseStatus.Verified) + 1,
            CaseCount(after, CaseStatus.Verified));

        Assert.Equal(before.Donations.SucceededCount + 1, after.Donations.SucceededCount);
        Assert.Equal(before.Donations.SucceededAmount + 500m, after.Donations.SucceededAmount);

        Assert.Equal(before.Allocations.AllocationCount + 1, after.Allocations.AllocationCount);
        Assert.Equal(before.Allocations.TotalAllocated + 200m, after.Allocations.TotalAllocated);
        // Unallocated = succeeded - refunded - allocated, so it grows by the unallocated remainder only.
        Assert.Equal(before.Allocations.UnallocatedAmount + 300m, after.Allocations.UnallocatedAmount);

        Assert.Equal(before.Payouts.Executed + 1, after.Payouts.Executed);
        Assert.Equal(before.Payouts.ExecutedAmount + 250m, after.Payouts.ExecutedAmount);

        Assert.Equal(before.SpecificNeeds.OpenCount + 1, after.SpecificNeeds.OpenCount);
        Assert.Equal(before.SpecificNeeds.EstimatedTotal + 300m, after.SpecificNeeds.EstimatedTotal);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.Donations.AnyAsync(item => item.Id == seeded.DonationId));
    }

    [Fact]
    public async Task UnallocatedFunds_SubtractFeesAndDoNotDoubleCountRefunds()
    {
        var token = await ManagerTokenAsync();
        var before = await ReadDashboardAsync(token);

        await SeedFeeAndRefundAsync();

        var after = await ReadDashboardAsync(token);

        // 500 succeeded with a 50 fee and 100 allocated leaves 350 genuinely unallocated.
        Assert.Equal(before.Allocations.UnallocatedAmount + 350m, after.Allocations.UnallocatedAmount);
        Assert.Equal(before.Allocations.TotalAllocated + 100m, after.Allocations.TotalAllocated);
        Assert.Equal(before.Donations.SucceededAmount + 500m, after.Donations.SucceededAmount);

        // The refunded donation is reported, but its amount is no longer allocatable, so it must
        // not be subtracted from the pool a second time.
        Assert.Equal(before.Donations.RefundedCount + 1, after.Donations.RefundedCount);
        Assert.Equal(before.Donations.RefundedAmount + 1000m, after.Donations.RefundedAmount);
    }

    [Fact]
    public async Task Dashboard_ReportsGuestDonationsSeparately()
    {
        var token = await ManagerTokenAsync();
        var before = await ReadDashboardAsync(token);

        await SeedGuestDonationAsync(amount: 300m);

        var after = await ReadDashboardAsync(token);

        Assert.Equal(before.Donations.GuestCount + 1, after.Donations.GuestCount);
        Assert.Equal(before.Donations.GuestAmount + 300m, after.Donations.GuestAmount);
        Assert.Equal(before.Donations.SucceededCount + 1, after.Donations.SucceededCount);
        Assert.Equal(before.Donations.SucceededAmount + 300m, after.Donations.SucceededAmount);
    }

    [Fact]
    public async Task Dashboard_ReportsConsumedAndReservedAllocations()
    {
        var token = await ManagerTokenAsync();
        var before = await ReadDashboardAsync(token);

        await SeedConsumptionAndReservationAsync(consumed: 120m, reserved: 100m);

        var after = await ReadDashboardAsync(token);

        Assert.Equal(before.Allocations.ConsumedAmount + 120m, after.Allocations.ConsumedAmount);
        Assert.Equal(before.Allocations.ReservedAmount + 100m, after.Allocations.ReservedAmount);
        Assert.Equal(before.Allocations.TotalFunds + 400m, after.Allocations.TotalFunds);
    }

    [Fact]
    public async Task Dashboard_ReportsNeedFundingStates()
    {
        var token = await ManagerTokenAsync();
        var before = await ReadDashboardAsync(token);

        await SeedNeedsAsync();

        var after = await ReadDashboardAsync(token);

        Assert.Equal(before.SpecificNeeds.FullyFundedCount + 1, after.SpecificNeeds.FullyFundedCount);
        Assert.Equal(before.SpecificNeeds.PartiallyFundedCount + 1, after.SpecificNeeds.PartiallyFundedCount);
        Assert.Equal(before.SpecificNeeds.UnfundedCount + 1, after.SpecificNeeds.UnfundedCount);
        Assert.Equal(before.SpecificNeeds.FundedTotal + 140m, after.SpecificNeeds.FundedTotal);
    }

    [Fact]
    public async Task Dashboard_ReportsPayoutsThatNeedReconciliation()
    {
        var token = await ManagerTokenAsync();
        var before = await ReadDashboardAsync(token);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var payout = Payout.Create(Guid.NewGuid(), 200m, PayoutMethod.Bank, DateTime.UtcNow, isFinal: true);
            payout.Status = PayoutStatus.Executed;
            payout.ExecutedAt = DateTime.UtcNow;
            payout.MarkReconciliationRequired("Case closure failed.", DateTime.UtcNow);
            db.Payouts.Add(payout);
            await db.SaveChangesAsync();
        }

        var after = await ReadDashboardAsync(token);

        Assert.Equal(
            before.Payouts.RequiresReconciliationCount + 1,
            after.Payouts.RequiresReconciliationCount);
        Assert.Equal(
            before.Operational.PayoutsRequiringReconciliation + 1,
            after.Operational.PayoutsRequiringReconciliation);
    }

    [Fact]
    public async Task Dashboard_PeriodFiltersByCreationTime()
    {
        var token = await ManagerTokenAsync();
        var now = DateTime.UtcNow;

        await SeedDatedDonationsAsync(now);

        var from = Uri.EscapeDataString(now.AddHours(-1).ToString("O"));
        var to = Uri.EscapeDataString(now.AddHours(1).ToString("O"));
        var response = await Client.SendAsync(GetWithToken($"{Url}?from={from}&to={to}", token));
        var body = await ReadApiAsync<DashboardSummaryDto>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        Assert.True(Math.Abs((body.Data!.Period.FromUtc!.Value - now.AddHours(-1)).TotalSeconds) < 1);
        Assert.True(Math.Abs((body.Data.Period.ToUtc!.Value - now.AddHours(1)).TotalSeconds) < 1);

        // A wider period includes the 2020 donation as well. The difference between the two
        // succeeded totals is exactly the donation that sits outside the narrow period.
        var wideFrom = Uri.EscapeDataString("2020-01-01T00:00:00Z");
        var wide = await ReadDashboardAsync($"{Url}?from={wideFrom}&to={to}", token);

        Assert.Equal(
            wide.Donations.SucceededAmount - 1000m,
            body.Data.Donations.SucceededAmount);
        Assert.Equal(wide.Donations.SucceededCount - 1, body.Data.Donations.SucceededCount);
    }

    [Fact]
    public async Task Dashboard_InvalidPeriod_ReturnsBadRequest()
    {
        var token = await ManagerTokenAsync();
        var from = Uri.EscapeDataString("2026-02-01T00:00:00Z");
        var to = Uri.EscapeDataString("2026-01-01T00:00:00Z");

        var response = await Client.SendAsync(GetWithToken($"{Url}?from={from}&to={to}", token));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadApiAsync<DashboardSummaryDto>(response);
        Assert.False(body.Succeeded);
    }

    [Fact]
    public async Task Dashboard_IsForbiddenForNonManagers()
    {
        var (auditorEmail, auditorPassword) = await CreateUserAsync(AppRoles.Auditor);
        var auditorToken = await LoginAsync(auditorEmail, auditorPassword);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(GetWithToken(Url, auditorToken))).StatusCode);

        var (reviewerEmail, reviewerPassword) = await CreateUserAsync(AppRoles.PayoutAuditor);
        var reviewerToken = await LoginAsync(reviewerEmail, reviewerPassword);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(GetWithToken(Url, reviewerToken))).StatusCode);

        var (beneficiaryEmail, beneficiaryPassword) = await CreateUserAsync(AppRoles.Beneficiary);
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(GetWithToken(Url, beneficiaryToken))).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync(Url)).StatusCode);
    }

    private Task<DashboardSummaryDto> ReadDashboardAsync(string token) => ReadDashboardAsync(Url, token);

    private async Task<DashboardSummaryDto> ReadDashboardAsync(string url, string token)
    {
        var response = await Client.SendAsync(GetWithToken(url, token));
        var body = await ReadApiAsync<DashboardSummaryDto>(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        return body.Data!;
    }

    private static int CaseCount(DashboardSummaryDto summary, string status) =>
        summary.CasesByStatus.FirstOrDefault(row => row.Status == status)?.Count ?? 0;

    private async Task<SeededData> SeedOperationalDataAsync(decimal amount, decimal allocated, decimal payout)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;

        var category = DonationCategory.Create(DonationCategoryNames.General);
        var donor = Donor.Create(Guid.NewGuid().ToString("N"), PreferredChannel.Email);
        var donation = Donation.Create(donor.Id, category.Id, amount, 0m, "EGP", now);
        donation.MarkSucceeded(now);

        var caseId = Guid.NewGuid();
        db.DonationCategories.Add(category);
        db.Donors.Add(donor);
        db.Donations.Add(donation);
        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = Guid.NewGuid(),
            CreatedByUserId = donor.UserId,
            Status = CaseStatus.Verified
        });

        var allocation = new DonationAllocation
        {
            Id = Guid.NewGuid(),
            DonationId = donation.Id,
            CaseId = caseId,
            Amount = allocated,
            AllocatedAt = now
        };
        db.DonationAllocations.Add(allocation);

        var payoutEntity = Payout.Create(caseId, payout, PayoutMethod.Bank, now, isFinal: true);
        payoutEntity.Status = PayoutStatus.Executed;
        payoutEntity.ExecutedAt = now;
        db.Payouts.Add(payoutEntity);

        db.Set<SpecificNeed>().Add(new SpecificNeed
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ValuedById = donor.UserId,
            Description = "School supplies",
            Category = "Education",
            EstimatedPrice = 300m,
            Status = NeedStatus.Open,
            CreatedAt = now
        });

        await db.SaveChangesAsync();
        return new SeededData(donation.Id, caseId);
    }

    private async Task SeedFeeAndRefundAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;

        var category = DonationCategory.Create(DonationCategoryNames.General);
        var donor = Donor.Create(Guid.NewGuid().ToString("N"), PreferredChannel.Email);
        var succeeded = Donation.Create(donor.Id, category.Id, 500m, 50m, "EGP", now);
        succeeded.MarkSucceeded(now);
        var refunded = Donation.Create(donor.Id, category.Id, 1000m, 0m, "EGP", now);
        refunded.MarkSucceeded(now);
        refunded.MarkRefunded();

        var caseId = Guid.NewGuid();
        db.DonationCategories.Add(category);
        db.Donors.Add(donor);
        db.Donations.AddRange(succeeded, refunded);
        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = Guid.NewGuid(),
            CreatedByUserId = donor.UserId,
            Status = CaseStatus.Verified
        });

        db.DonationAllocations.Add(new DonationAllocation
        {
            Id = Guid.NewGuid(),
            DonationId = succeeded.Id,
            CaseId = caseId,
            Amount = 100m,
            AllocatedAt = now
        });

        await db.SaveChangesAsync();
    }

    private async Task SeedGuestDonationAsync(decimal amount)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;

        var donation = Donation.CreateGuest(
            "guest@example.test",
            Guid.NewGuid().ToString("N"),
            amount,
            0m,
            "EGP",
            now);
        donation.MarkSucceeded(now);
        db.Donations.Add(donation);
        await db.SaveChangesAsync();
    }

    private async Task SeedConsumptionAndReservationAsync(decimal consumed, decimal reserved)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;

        var category = DonationCategory.Create(DonationCategoryNames.General);
        var donor = Donor.Create(Guid.NewGuid().ToString("N"), PreferredChannel.Email);
        var donation = Donation.Create(donor.Id, category.Id, 400m, 0m, "EGP", now);
        donation.MarkSucceeded(now);

        var caseId = Guid.NewGuid();
        var allocation = new DonationAllocation
        {
            Id = Guid.NewGuid(),
            DonationId = donation.Id,
            CaseId = caseId,
            Amount = 400m,
            AllocatedAt = now
        };
        var payout = Payout.Create(caseId, 250m, PayoutMethod.Bank, now);

        db.DonationCategories.Add(category);
        db.Donors.Add(donor);
        db.Donations.Add(donation);
        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = Guid.NewGuid(),
            CreatedByUserId = donor.UserId,
            Status = CaseStatus.Verified
        });
        db.DonationAllocations.Add(allocation);
        db.Payouts.Add(payout);
        db.PayoutAllocationSources.Add(new PayoutAllocationSource
        {
            Id = Guid.NewGuid(),
            PayoutId = payout.Id,
            AllocationId = allocation.Id,
            Amount = reserved
        });
        db.AllocationConsumptions.Add(new AllocationConsumption
        {
            Id = Guid.NewGuid(),
            AllocationId = allocation.Id,
            Type = AllocationConsumptionType.Payout,
            PayoutId = payout.Id,
            Amount = consumed,
            ConsumedAt = now
        });

        await db.SaveChangesAsync();
    }

    private async Task SeedNeedsAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;
        var caseId = Guid.NewGuid();

        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = Guid.NewGuid(),
            CreatedByUserId = Guid.NewGuid().ToString("N"),
            Status = CaseStatus.Verified
        });
        db.Set<SpecificNeed>().AddRange(
            new SpecificNeed
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                ValuedById = Guid.NewGuid().ToString("N"),
                Description = "Fully funded need",
                Category = "Education",
                EstimatedPrice = 100m,
                FundedAmount = 100m,
                Status = NeedStatus.Funded,
                CreatedAt = now
            },
            new SpecificNeed
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                ValuedById = Guid.NewGuid().ToString("N"),
                Description = "Partially funded need",
                Category = "Education",
                EstimatedPrice = 100m,
                FundedAmount = 40m,
                Status = NeedStatus.Open,
                CreatedAt = now
            },
            new SpecificNeed
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                ValuedById = Guid.NewGuid().ToString("N"),
                Description = "Unfunded need",
                Category = "Health",
                EstimatedPrice = 100m,
                FundedAmount = 0m,
                Status = NeedStatus.Open,
                CreatedAt = now
            });

        await db.SaveChangesAsync();
    }

    private async Task SeedDatedDonationsAsync(DateTime now)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var category = DonationCategory.Create(DonationCategoryNames.General);
        var donor = Donor.Create(Guid.NewGuid().ToString("N"), PreferredChannel.Email);
        var old = Donation.Create(donor.Id, category.Id, 1000m, 0m, "EGP", new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        old.MarkSucceeded(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var current = Donation.Create(donor.Id, category.Id, 50m, 0m, "EGP", now);
        current.MarkSucceeded(now);

        db.DonationCategories.Add(category);
        db.Donors.Add(donor);
        db.Donations.AddRange(old, current);
        await db.SaveChangesAsync();
    }

    private async Task<string> ManagerTokenAsync()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Manager);
        return await LoginAsync(email, password);
    }

    private sealed record SeededData(Guid DonationId, Guid CaseId);
}
