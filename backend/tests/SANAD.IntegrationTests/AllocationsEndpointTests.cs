using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Payouts;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public sealed class AllocationsEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task ConfirmingADonation_WritesDonationAndFeeLedgerEntries()
    {
        var before = await BalanceAsync();

        var donationId = await SeedSucceededDonationAsync(1000m, 50m);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entries = await db.LedgerEntries.Where(entry => entry.DonationId == donationId).ToListAsync();
        Assert.Equal(2, entries.Count);
        Assert.Equal(1000m, entries.Single(entry => entry.EntryType == LedgerEntryType.Donation).Amount);
        Assert.Equal(50m, entries.Single(entry => entry.EntryType == LedgerEntryType.Fee).Amount);
        Assert.Equal(before + 950m, await BalanceAsync());
    }

    [Fact]
    public async Task ADonationWithNoFee_WritesOnlyTheDonationEntry()
    {
        var donationId = await SeedSucceededDonationAsync(400m, 0m);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entries = await db.LedgerEntries.Where(entry => entry.DonationId == donationId).ToListAsync();
        Assert.Equal(1, entries.Count);
        Assert.Equal(LedgerEntryType.Donation, entries[0].EntryType);
    }

    [Fact]
    public async Task APendingDonation_WritesNothing()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var category = DonationCategory.Create(DonationCategoryNames.General);
        var donation = Donation.Create(Guid.NewGuid(), category.Id, 700m, 0m, "EGP", DateTime.UtcNow);
        db.DonationCategories.Add(category);
        db.Donations.Add(donation);
        await db.SaveChangesAsync();

        Assert.False(await db.LedgerEntries.AnyAsync(entry => entry.DonationId == donation.Id));
    }

    [Fact]
    public async Task Payout_CanBeExecuted_AfterADonationIsConfirmed()
    {
        await SeedSucceededDonationAsync(3000m, 0m);
        var caseId = await SeedEligibleCaseAsync();
        var manager = await TokenAsync(AppRoles.Manager);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var treasurer = await TokenAsync(AppRoles.Treasurer);
        var created = (await ReadApiAsync<PayoutDto>(
            await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 900, method = "Bank" }))).Data!;

        await PostOkAsync(manager, $"/api/payouts/{created.Id}/authorize", new { });
        await PostOkAsync(auditor, $"/api/payouts/{created.Id}/audit/approve", new { });
        var executed = await PostOkAsync(treasurer, $"/api/payouts/{created.Id}/execute", new { reference = "TRX-DON" });

        Assert.Equal("Executed", (await ReadApiAsync<PayoutDto>(executed)).Data!.Status);
    }

    [Fact]
    public async Task Run_AllocatesDonationToTheNeed_AndMarksItFunded()
    {
        await SeedSucceededDonationAsync(2000m, 100m, DonationCategoryNames.Education);
        var caseId = await SeedEligibleCaseAsync();
        var needId = await SeedNeedAsync(caseId, 300m, partialAllowed: false);
        var manager = await TokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Post, "/api/allocations/run", manager);
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var allocations = await db.DonationAllocations.Where(item => item.NeedId == needId).ToListAsync();
        Assert.Equal(300m, allocations.Sum(item => item.Amount));
        Assert.True(allocations.All(item => item.CaseId == caseId));
        var need = await db.Set<SpecificNeed>().SingleAsync(item => item.Id == needId);
        Assert.Equal(300m, need.FundedAmount);
        Assert.Equal(NeedStatus.Funded, need.Status);
        var allocationIds = allocations.Select(item => (Guid?)item.Id).ToList();
        var ledgerCount = await db.LedgerEntries
            .CountAsync(entry => entry.EntryType == LedgerEntryType.Allocation &&
                                 allocationIds.Contains(entry.AllocationId));
        Assert.Equal(allocations.Count, ledgerCount);
    }

    [Fact]
    public async Task Run_NeverAuthorizesOrExecutesAPayout()
    {
        await SeedSucceededDonationAsync(1500m, 0m, DonationCategoryNames.Education);
        var caseId = await SeedEligibleCaseAsync();
        await SeedNeedAsync(caseId, 200m, partialAllowed: false);
        var manager = await TokenAsync(AppRoles.Manager);

        await SendAsync(HttpMethod.Post, "/api/allocations/run", manager);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.Payouts.AnyAsync(payout => payout.CaseId == caseId));
    }

    [Fact]
    public async Task Run_SkipsTheNeedOfACaseWithoutAScore()
    {
        await SeedSucceededDonationAsync(1500m, 0m, DonationCategoryNames.Education);
        var caseId = await SeedEligibleCaseAsync(scored: false);
        var needId = await SeedNeedAsync(caseId, 200m, partialAllowed: true);
        var manager = await TokenAsync(AppRoles.Manager);

        await SendAsync(HttpMethod.Post, "/api/allocations/run", manager);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.DonationAllocations.AnyAsync(item => item.NeedId == needId));
    }

    [Fact]
    public async Task Run_DoesNotPartiallyFundANeedThatRequiresFullFunding()
    {
        await SeedSucceededDonationAsync(500m, 0m, DonationCategoryNames.Education);
        var caseId = await SeedEligibleCaseAsync();
        var needId = await SeedNeedAsync(caseId, 50_000_000m, partialAllowed: false);
        var manager = await TokenAsync(AppRoles.Manager);

        await SendAsync(HttpMethod.Post, "/api/allocations/run", manager);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var need = await db.Set<SpecificNeed>().SingleAsync(item => item.Id == needId);
        Assert.Equal(0m, need.FundedAmount);
        Assert.Equal(NeedStatus.Open, need.Status);
    }

    [Fact]
    public async Task Allocations_AreListedForTheManager()
    {
        await SeedSucceededDonationAsync(2000m, 0m, DonationCategoryNames.Education);
        var caseId = await SeedEligibleCaseAsync();
        await SeedNeedAsync(caseId, 250m, partialAllowed: false);
        var manager = await TokenAsync(AppRoles.Manager);
        await SendAsync(HttpMethod.Post, "/api/allocations/run", manager);

        var response = await SendAsync(HttpMethod.Get, $"/api/allocations?caseId={caseId}", manager);
        var list = (await ReadApiAsync<List<AllocationDto>>(response)).Data!;
        var raw = await SendAsync(HttpMethod.Get, $"/api/allocations?caseId={caseId}", manager);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(250m, list.Sum(item => item.Amount));
        Assert.False((await raw.Content.ReadAsStringAsync()).Contains("family", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Allocation_IsLimitedToTheManager()
    {
        var treasurer = await TokenAsync(AppRoles.Treasurer);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var beneficiary = await TokenAsync(AppRoles.Beneficiary);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Post, "/api/allocations/run", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/allocations/run", treasurer)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/allocations", auditor)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/allocations/run", beneficiary)).StatusCode);
    }

    private async Task<decimal> BalanceAsync()
    {
        using var scope = Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IPayoutRepository>().GetAvailableBalanceAsync();
    }

    private async Task<HttpResponseMessage> PostOkAsync(string token, string url, object body)
    {
        var response = await SendAsync(HttpMethod.Post, url, token, body);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, content);
        return response;
    }

    private async Task<string> TokenAsync(string role)
    {
        var (email, password) = await CreateUserAsync(role);
        return await LoginAsync(email, password);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request);
    }

    private async Task<Guid> SeedSucceededDonationAsync(
        decimal amount,
        decimal fee,
        string categoryName = DonationCategoryNames.General)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var category = DonationCategory.Create(categoryName);
        var donation = Donation.Create(Guid.NewGuid(), category.Id, amount, fee, "EGP", DateTime.UtcNow);

        db.DonationCategories.Add(category);
        db.Donations.Add(donation);
        await db.SaveChangesAsync();

        donation.MarkSucceeded(DateTime.UtcNow);
        await db.SaveChangesAsync();
        return donation.Id;
    }

    private async Task<Guid> SeedEligibleCaseAsync(bool scored = true)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var caseId = Guid.NewGuid();

        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = Guid.NewGuid(),
            CreatedByUserId = "seed-officer",
            Status = CaseStatus.Verified
        });
        db.CaseApprovals.Add(new CaseApproval
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ActorId = "seed-manager",
            Step = CaseApprovalStep.Eligibility,
            Decision = CaseApprovalDecision.Approved,
            DecidedAt = DateTime.UtcNow
        });

        if (scored)
        {
            db.Set<ScoreResult>().Add(new ScoreResult
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                PriorityScore = 70m,
                PriorityBand = "High",
                CalculatedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
        return caseId;
    }

    private async Task<Guid> SeedNeedAsync(Guid caseId, decimal price, bool partialAllowed)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var need = new SpecificNeed
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ValuedById = "seed-officer",
            Description = "School supplies",
            Category = "Education",
            EstimatedPrice = price,
            Status = NeedStatus.Open,
            PartialAssistanceSuitable = partialAllowed,
            PartialAssistanceReason = "Seeded for tests",
            CreatedAt = DateTime.UtcNow
        };

        db.Set<SpecificNeed>().Add(need);
        await db.SaveChangesAsync();
        return need.Id;
    }
}
