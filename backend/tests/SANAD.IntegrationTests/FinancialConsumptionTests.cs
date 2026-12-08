using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Payouts;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

/// <summary>
/// An executed payout must consume the allocation amounts that funded it. Paid-out money must
/// never be released by a later refund or withdrawal, and must never become available again.
/// </summary>
public sealed class FinancialConsumptionTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task ExecutedPayout_ConsumesItsSources_AndRefundReleasesOnlyTheRemainder()
    {
        var (caseId, educationDonationId, generalDonationId, needId, _) = await SeedFundedCaseAsync(600m, 1000m, 600m);
        var manager = await TokenAsync(AppRoles.Manager);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var treasurer = await TokenAsync(AppRoles.Treasurer);

        await RunAllocationsAsync(manager);
        var payout = await CreateAndExecutePayoutAsync(manager, auditor, treasurer, caseId, 200m, isFinal: false);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // The payout is funded by its own allocation row and consumes exactly that amount.
        var payoutSource = await db.PayoutAllocationSources.AsNoTracking()
            .SingleAsync(item => item.PayoutId == payout.Id);
        var consumption = await db.AllocationConsumptions.SingleAsync(item =>
            item.AllocationId == payoutSource.AllocationId && item.Type == AllocationConsumptionType.Payout);
        Assert.Equal(200m, consumption.Amount);
        Assert.Equal(payout.Id, consumption.PayoutId);

        var needAllocation = await db.DonationAllocations.AsNoTracking()
            .SingleAsync(item => item.NeedId == needId);
        var allocations = scope.ServiceProvider.GetRequiredService<IAllocationRepository>();
        var remaining = await allocations.GetAvailableNeedAllocationsAsync(caseId, needId);
        Assert.Equal(600m, remaining.Sum(item => item.RemainingAmount));

        var donations = scope.ServiceProvider.GetRequiredService<IDonationService>();

        // Refunding the donated money that funded the executed payout must release nothing.
        var paidOutRefund = await donations.RefundAsync(generalDonationId);
        Assert.True(paidOutRefund.Succeeded, paidOutRefund.Error);
        Assert.False(await db.AllocationReleases.AnyAsync(item => item.AllocationId == payoutSource.AllocationId));

        // Refunding the need donation releases only its unconsumed amount.
        var refunded = await donations.RefundAsync(educationDonationId);
        Assert.True(refunded.Succeeded, refunded.Error);

        db.ChangeTracker.Clear();
        var release = await db.AllocationReleases.SingleAsync(item => item.AllocationId == needAllocation.Id);
        Assert.Equal(AllocationReleaseReason.Refund, release.Reason);
        Assert.Equal(600m, release.Amount);
        Assert.Equal(1, await db.AllocationConsumptions.CountAsync(item => item.AllocationId == payoutSource.AllocationId));
    }

    [Fact]
    public async Task Withdrawal_AfterExecutedPayout_ReleasesOnlyTheUnpaidRemainder()
    {
        var (caseId, _, _, needId, familyOwnerId) = await SeedFundedCaseAsync(600m, 1000m, 600m);
        var manager = await TokenAsync(AppRoles.Manager);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var treasurer = await TokenAsync(AppRoles.Treasurer);

        await RunAllocationsAsync(manager);
        var payout = await CreateAndExecutePayoutAsync(manager, auditor, treasurer, caseId, 200m, isFinal: false);

        using var scope = Factory.Services.CreateScope();
        var cases = scope.ServiceProvider.GetRequiredService<ICaseService>();
        var withdrawn = await cases.WithdrawCaseAsync(
            caseId,
            familyOwnerId,
            new CaseDecisionRequest { Comment = "Family withdrew the request." });
        Assert.True(withdrawn.Succeeded, withdrawn.Message);

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.ChangeTracker.Clear();
        var payoutSource = await db.PayoutAllocationSources.AsNoTracking()
            .SingleAsync(item => item.PayoutId == payout.Id);
        var needAllocation = await db.DonationAllocations.AsNoTracking()
            .SingleAsync(item => item.NeedId == needId);
        var release = await db.AllocationReleases.SingleAsync(item => item.AllocationId == needAllocation.Id);
        Assert.Equal(AllocationReleaseReason.Withdrawal, release.Reason);
        Assert.Equal(600m, release.Amount);
        Assert.Equal(CaseStatus.Withdrawn, (await db.Cases.AsNoTracking().SingleAsync(item => item.Id == caseId)).Status);
        Assert.Equal(PayoutStatus.Executed, (await db.Payouts.AsNoTracking().SingleAsync(item => item.Id == payout.Id)).Status);
        Assert.Equal(1, await db.AllocationConsumptions.CountAsync(item => item.AllocationId == payoutSource.AllocationId));
        Assert.False(await db.AllocationReleases.AnyAsync(item => item.AllocationId == payoutSource.AllocationId));

        // The retry used for recovery is idempotent: nothing remains to release.
        var releases = scope.ServiceProvider.GetRequiredService<IAllocationReleaseService>();
        Assert.Equal(0, await releases.ReleaseCaseWithdrawalAsync(caseId));
        Assert.Equal(1, await db.AllocationReleases.CountAsync(item => item.AllocationId == needAllocation.Id));
    }

    [Fact]
    public async Task DocumentReviewer_ReceivesNoFinancialNeedFields()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var caseId = Guid.NewGuid();
        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = Guid.NewGuid(),
            CreatedByUserId = "seed-officer",
            Status = CaseStatus.PendingReview,
            CurrentSubmissionCycleId = Guid.NewGuid()
        });
        db.Set<SpecificNeed>().Add(new SpecificNeed
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ValuedById = "seed-officer",
            Description = "School supplies",
            Category = DonationCategoryNames.Education,
            EstimatedPrice = 750m,
            FundedAmount = 250m,
            Status = NeedStatus.Funded,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var reviewer = await TokenAsync(AppRoles.DocumentReviewer);

        var review = await SendAsync(HttpMethod.Get, $"/api/needs/cases/{caseId}/review", reviewer);
        var reviewRaw = await review.Content.ReadAsStringAsync();
        Assert.True(review.StatusCode == HttpStatusCode.OK, reviewRaw);
        Assert.Contains("School supplies", reviewRaw);
        Assert.DoesNotContain("estimatedPrice", reviewRaw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fundedAmount", reviewRaw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("750", reviewRaw);
        Assert.DoesNotContain("250", reviewRaw);

        var full = await SendAsync(HttpMethod.Get, $"/api/needs/cases/{caseId}", reviewer);
        Assert.Equal(HttpStatusCode.Forbidden, full.StatusCode);
    }

    private async Task RunAllocationsAsync(string manager)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/allocations/run", manager);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
    }

    private async Task<PayoutDto> CreateAndExecutePayoutAsync(
        string manager,
        string auditor,
        string treasurer,
        Guid caseId,
        decimal amount,
        bool isFinal)
    {
        var created = (await ReadApiAsync<PayoutDto>(await SendAsync(
            HttpMethod.Post,
            "/api/payouts",
            manager,
            new { caseId, amount, method = "Bank", isFinal }))).Data!;

        // The allocation run links confirmed money to the requested payout.
        await RunAllocationsAsync(manager);

        await ActAsync(manager, created.Id, "authorize", new { });
        await ActAsync(auditor, created.Id, "audit/approve", new { });
        return await ActAsync(treasurer, created.Id, "execute", new { reference = "TRX-CONSUME" });
    }

    private async Task<PayoutDto> ActAsync(string token, Guid id, string action, object body)
    {
        var response = await SendAsync(HttpMethod.Post, $"/api/payouts/{id}/{action}", token, body);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, content);
        return (await ReadApiAsync<PayoutDto>(response)).Data!;
    }

    private async Task<string> TokenAsync(params string[] roles)
    {
        var (email, password) = await CreateUserAsync(roles);
        return await LoginAsync(email, password);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token,
        object? body = null)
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

    private async Task<(Guid CaseId, Guid EducationDonationId, Guid GeneralDonationId, Guid NeedId, string FamilyOwnerId)> SeedFundedCaseAsync(
        decimal educationAmount,
        decimal generalAmount,
        decimal needPrice)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var educationCategory = DonationCategory.Create(DonationCategoryNames.Education);
        var generalCategory = DonationCategory.Create(DonationCategoryNames.General);
        var educationDonation = Donation.Create(
            Guid.NewGuid(), educationCategory.Id, educationAmount, 0m, "EGP", DateTime.UtcNow);
        var generalDonation = Donation.Create(
            Guid.NewGuid(), generalCategory.Id, generalAmount, 0m, "EGP", DateTime.UtcNow);
        var caseId = Guid.NewGuid();
        var cycleId = Guid.NewGuid();
        var familyOwnerId = $"beneficiary-{Guid.NewGuid():N}";
        var family = new Family
        {
            Id = Guid.NewGuid(),
            PrimaryBeneficiaryUserId = familyOwnerId,
            HeadFullNameEnc = "enc-head",
            AddressEnc = "enc-address",
            PhoneEnc = "enc-phone",
            Governorate = "Cairo",
            CreatedAt = DateTime.UtcNow
        };

        db.AddRange(educationCategory, generalCategory, educationDonation, generalDonation, family);
        db.PaymentTransactions.Add(PaymentTransaction.Create(
            educationDonation.Id, "Fake", $"GW-E-{Guid.NewGuid():N}", "Succeeded"));
        db.PaymentTransactions.Add(PaymentTransaction.Create(
            generalDonation.Id, "Fake", $"GW-G-{Guid.NewGuid():N}", "Succeeded"));
        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = family.Id,
            CreatedByUserId = "seed-officer",
            Status = CaseStatus.Verified,
            CurrentSubmissionCycleId = cycleId
        });
        db.CaseApprovals.Add(new CaseApproval
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ActorId = "seed-manager",
            Step = CaseApprovalStep.Eligibility,
            Decision = CaseApprovalDecision.Approved,
            SubmissionCycleId = cycleId,
            DecidedAt = DateTime.UtcNow
        });
        db.Set<ScoreResult>().Add(new ScoreResult
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            PriorityScore = 80m,
            PriorityBand = "High",
            CalculatedAt = DateTime.UtcNow
        });
        var need = new SpecificNeed
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ValuedById = "seed-officer",
            Description = "School supplies",
            Category = DonationCategoryNames.Education,
            EstimatedPrice = needPrice,
            Status = NeedStatus.Open,
            PartialAssistanceSuitable = false,
            CreatedAt = DateTime.UtcNow
        };
        db.Set<SpecificNeed>().Add(need);
        await db.SaveChangesAsync();

        educationDonation.MarkSucceeded(DateTime.UtcNow);
        generalDonation.MarkSucceeded(DateTime.UtcNow);
        await db.SaveChangesAsync();
        return (caseId, educationDonation.Id, generalDonation.Id, need.Id, familyOwnerId);
    }
}
