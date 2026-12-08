using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

/// <summary>
/// Integration seams that connect modules: webhook idempotency, refund/withdrawal releases, and
/// notification publishing from business events.
/// </summary>
public sealed class CrossModuleIntegrationTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task DuplicateWebhook_AppliesOnce_AndPublishesOneNotification()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var category = DonationCategory.Create(DonationCategoryNames.General);
        var donor = Donor.Create("donor-user", PreferredChannel.Email);
        var donation = Donation.Create(donor.Id, category.Id, 500m, 0m, "EGP", DateTime.UtcNow);
        var transaction = PaymentTransaction.Create(donation.Id, "Fake", "GW-DUP-1", "Pending");
        db.AddRange(category, donor, donation, transaction);
        await db.SaveChangesAsync();

        var webhooks = scope.ServiceProvider.GetRequiredService<IPaymentWebhookService>();
        const string payload = "{\"gatewayRef\":\"GW-DUP-1\",\"succeeded\":true}";

        var first = await webhooks.HandleVerifiedAsync(new GatewayWebhookEvent("GW-DUP-1", true), payload);
        var second = await webhooks.HandleVerifiedAsync(new GatewayWebhookEvent("GW-DUP-1", true), payload);

        Assert.Equal(WebhookOutcome.Processed, first);
        Assert.Equal(WebhookOutcome.Duplicate, second);

        db.ChangeTracker.Clear();
        var stored = await db.Donations.AsNoTracking().SingleAsync(item => item.Id == donation.Id);
        Assert.Equal(DonationStatus.Succeeded, stored.Status);
        Assert.Equal(1, await db.PaymentWebhookEvents.CountAsync(item => item.GatewayRef == "GW-DUP-1"));
        Assert.Equal(1, await db.LedgerEntries.CountAsync(entry =>
            entry.DonationId == donation.Id && entry.EntryType == LedgerEntryType.Donation));
        Assert.Equal(1, await db.Set<NotificationOutbox>().CountAsync(item =>
            item.DonationId == donation.Id && item.Type == NotificationType.DonationImpact));
    }

    [Fact]
    public async Task Refund_ReleasesTheOutstandingAllocation_AndKeepsHistory()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var category = DonationCategory.Create(DonationCategoryNames.Health);
        var donor = Donor.Create("donor-refund", PreferredChannel.Email);
        var donation = Donation.Create(donor.Id, category.Id, 1000m, 0m, "EGP", DateTime.UtcNow);
        var (family, caseId) = NewFamilyCase();
        var need = NewNeed(caseId, 300m, DonationCategoryNames.Health);
        db.AddRange(category, donor, donation, family);
        db.PaymentTransactions.Add(PaymentTransaction.Create(donation.Id, "Fake", "GW-REFUND-1", "Succeeded"));
        db.Cases.Add(NewCase(caseId, family.Id));
        db.CaseApprovals.Add(NewApproval(caseId));
        db.Set<ScoreResult>().Add(NewScore(caseId));
        db.Set<SpecificNeed>().Add(need);
        await db.SaveChangesAsync();

        donation.MarkSucceeded(DateTime.UtcNow);
        await db.SaveChangesAsync();

        var allocations = scope.ServiceProvider.GetRequiredService<IAllocationService>();
        var run = await allocations.RunAsync();
        Assert.True(run.Succeeded);

        db.ChangeTracker.Clear();
        var allocation = await db.DonationAllocations.SingleOrDefaultAsync(item => item.NeedId == need.Id);
        Assert.True(
            allocation is not null,
            $"No allocation for the seeded need. created={run.Data?.AllocationsCreated}, total={run.Data?.TotalAllocated}, needs={await db.Set<SpecificNeed>().CountAsync()}");
        Assert.Equal(donation.Id, allocation!.DonationId);

        var donations = scope.ServiceProvider.GetRequiredService<IDonationService>();
        var refunded = await donations.RefundAsync(donation.Id);
        Assert.True(refunded.Succeeded, refunded.Error);

        db.ChangeTracker.Clear();
        Assert.Equal(DonationStatus.Refunded,
            (await db.Donations.AsNoTracking().SingleAsync(item => item.Id == donation.Id)).Status);
        Assert.Equal(1, await db.LedgerEntries.CountAsync(entry =>
            entry.DonationId == donation.Id && entry.EntryType == LedgerEntryType.Refund));

        var release = await db.AllocationReleases.SingleAsync(item => item.AllocationId == allocation.Id);
        Assert.Equal(AllocationReleaseReason.Refund, release.Reason);
        Assert.Equal(allocation.Amount, release.Amount);
        Assert.Equal(donation.Id, release.ReferenceId);
        Assert.Equal(allocation.Amount, (await db.DonationAllocations.AsNoTracking()
            .SingleAsync(item => item.Id == allocation.Id)).Amount);
    }

    [Fact]
    public async Task Withdrawal_ReleasesOutstandingAllocations_AndConsumesNothing()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var category = DonationCategory.Create(DonationCategoryNames.Education);
        var donation = Donation.Create(Guid.NewGuid(), category.Id, 1000m, 0m, "EGP", DateTime.UtcNow);
        var (family, caseId) = NewFamilyCase();
        var need = NewNeed(caseId, 400m, DonationCategoryNames.Education);
        db.AddRange(category, donation, family);
        db.Cases.Add(NewCase(caseId, family.Id));
        db.CaseApprovals.Add(NewApproval(caseId));
        db.Set<ScoreResult>().Add(NewScore(caseId));
        db.Set<SpecificNeed>().Add(need);
        await db.SaveChangesAsync();

        donation.MarkSucceeded(DateTime.UtcNow);
        await db.SaveChangesAsync();

        var allocations = scope.ServiceProvider.GetRequiredService<IAllocationService>();
        Assert.True((await allocations.RunAsync()).Succeeded);

        var cases = scope.ServiceProvider.GetRequiredService<ICaseService>();
        var withdrawn = await cases.WithdrawCaseAsync(
            caseId,
            family.PrimaryBeneficiaryUserId,
            new CaseDecisionRequest { Comment = "No longer needed." });

        Assert.True(withdrawn.Succeeded);

        db.ChangeTracker.Clear();
        Assert.Equal(CaseStatus.Withdrawn,
            (await db.Cases.AsNoTracking().SingleAsync(item => item.Id == caseId)).Status);

        var allocation = await db.DonationAllocations.SingleAsync(item => item.NeedId == need.Id);
        var release = await db.AllocationReleases.SingleAsync(item => item.AllocationId == allocation.Id);
        Assert.Equal(AllocationReleaseReason.Withdrawal, release.Reason);
        Assert.Equal(allocation.Amount, release.Amount);
        Assert.Equal(caseId, release.ReferenceId);
        Assert.False(await db.AllocationConsumptions.AnyAsync(item => item.AllocationId == allocation.Id));
        Assert.Equal(need.EstimatedPrice, (await db.Set<SpecificNeed>().AsNoTracking()
            .SingleAsync(item => item.Id == need.Id)).FundedAmount);
    }

    [Fact]
    public async Task CaseStatusPublisher_WritesNotificationsForTheFamilyBeneficiary()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var (family, caseId) = NewFamilyCase();
        db.Add(family);
        db.Cases.Add(NewCase(caseId, family.Id));
        await db.SaveChangesAsync();

        var publisher = scope.ServiceProvider.GetRequiredService<IBusinessNotificationPublisher>();
        await publisher.CaseStatusChangedAsync(caseId, CaseStatus.Verified);

        var notification = await db.Set<NotificationOutbox>()
            .SingleAsync(item => item.CaseId == caseId && item.Type == NotificationType.CaseStatus);
        Assert.Equal(family.PrimaryBeneficiaryUserId, notification.UserId);
        Assert.Contains("موثّقة", notification.Body);
        Assert.Null(notification.SentAt);
    }

    private static (Family Family, Guid CaseId) NewFamilyCase()
    {
        var family = new Family
        {
            Id = Guid.NewGuid(),
            PrimaryBeneficiaryUserId = $"beneficiary-{Guid.NewGuid():N}",
            HeadFullNameEnc = "enc-head",
            AddressEnc = "enc-address",
            PhoneEnc = "enc-phone",
            Governorate = "Cairo",
            CreatedAt = DateTime.UtcNow
        };

        return (family, Guid.NewGuid());
    }

    private static Case NewCase(Guid caseId, Guid familyId) => new()
    {
        Id = caseId,
        FamilyId = familyId,
        CreatedByUserId = "seed-officer",
        Status = CaseStatus.Verified,
        CurrentSubmissionCycleId = null
    };

    private static CaseApproval NewApproval(Guid caseId) => new()
    {
        Id = Guid.NewGuid(),
        CaseId = caseId,
        ActorId = "seed-manager",
        Step = CaseApprovalStep.Eligibility,
        Decision = CaseApprovalDecision.Approved,
        SubmissionCycleId = null,
        DecidedAt = DateTime.UtcNow
    };

    private static ScoreResult NewScore(Guid caseId) => new()
    {
        Id = Guid.NewGuid(),
        CaseId = caseId,
        PriorityScore = 70m,
        PriorityBand = "High",
        CalculatedAt = DateTime.UtcNow
    };

    private static SpecificNeed NewNeed(Guid caseId, decimal price, string category) => new()
    {
        Id = Guid.NewGuid(),
        CaseId = caseId,
        ValuedById = "seed-officer",
        Description = "Seeded need",
        Category = category,
        EstimatedPrice = price,
        Status = NeedStatus.Open,
        PartialAssistanceSuitable = false,
        CreatedAt = DateTime.UtcNow
    };
}
