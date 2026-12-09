using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Common;
using SANAD.Application.Features.Payouts;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

/// <summary>
/// A payout whose transfer succeeded but whose case-closure step failed must be flagged for
/// reconciliation, must never be executed twice, and must be recoverable without a new transfer.
/// </summary>
public sealed class PayoutReconciliationTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task ClosureFailure_FlagsReconciliation_AndRecoveryNeverRepeatsThePayout()
    {
        await SeedFundsAsync(10000m);
        var (caseId, _) = await SeedEligibleCaseAsync(closureCycleMismatch: true);
        var manager = await TokenAsync(AppRoles.Manager);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var treasurer = await TokenAsync(AppRoles.Treasurer);

        var created = (await ReadApiAsync<PayoutDto>(await SendAsync(
            HttpMethod.Post,
            "/api/payouts",
            manager,
            new { caseId, amount = 700, method = "Bank", isFinal = true }))).Data!;
        await ActAsync(manager, created.Id, "authorize", new { });
        await ActAsync(auditor, created.Id, "audit/approve", new { });

        var executeResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/payouts/{created.Id}/execute",
            treasurer,
            new { reference = "TRX-RECON" });
        var executeRaw = await executeResponse.Content.ReadAsStringAsync();
        Assert.True(executeResponse.StatusCode == HttpStatusCode.OK, executeRaw);

        var executed = (await ReadApiAsync<PayoutDto>(executeResponse)).Data!;
        Assert.Equal("Executed", executed.Status);
        Assert.True(executed.RequiresReconciliation);
        Assert.Contains("reconciliation", executeRaw, StringComparison.OrdinalIgnoreCase);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(CaseStatus.Verified, (await db.Cases.AsNoTracking().SingleAsync(item => item.Id == caseId)).Status);
        Assert.Equal(1, await db.LedgerEntries.CountAsync(entry => entry.PayoutId == created.Id));

        // The business event produced an in-app notification for the beneficiary.
        Assert.True(await db.Set<NotificationOutbox>().AnyAsync(item =>
            item.PayoutId == created.Id && item.Type == NotificationType.PayoutImpact));

        // Reconciliation still fails while the closure precondition is unmet, and the flag stays.
        var stillBlocked = await SendAsync(
            HttpMethod.Post,
            $"/api/payouts/{created.Id}/reconcile-closure",
            manager,
            new { });
        Assert.Equal(HttpStatusCode.BadRequest, stillBlocked.StatusCode);

        // Correct the underlying case state, then reconcile the closure only.
        var caseEntity = await db.Cases.SingleAsync(item => item.Id == caseId);
        var approval = await db.CaseApprovals.SingleAsync(item => item.CaseId == caseId);
        approval.SubmissionCycleId = caseEntity.CurrentSubmissionCycleId;
        await db.SaveChangesAsync();

        var reconciledResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/payouts/{created.Id}/reconcile-closure",
            manager,
            new { });
        var reconciledRaw = await reconciledResponse.Content.ReadAsStringAsync();
        Assert.True(reconciledResponse.StatusCode == HttpStatusCode.OK, reconciledRaw);
        var reconciled = (await ReadApiAsync<PayoutDto>(reconciledResponse)).Data!;
        Assert.False(reconciled.RequiresReconciliation);

        db.ChangeTracker.Clear();
        Assert.Equal(CaseStatus.Closed, (await db.Cases.AsNoTracking().SingleAsync(item => item.Id == caseId)).Status);

        // Executing the final payout again is a no-op and writes no second transfer.
        await ActAsync(treasurer, created.Id, "execute", new { reference = "TRX-AGAIN" });
        Assert.Equal(1, await db.LedgerEntries.CountAsync(entry => entry.PayoutId == created.Id));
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

    private async Task<(Guid CaseId, string BeneficiaryUserId)> SeedEligibleCaseAsync(bool closureCycleMismatch)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var caseId = Guid.NewGuid();
        var submissionCycleId = Guid.NewGuid();
        var beneficiaryUserId = $"beneficiary-{Guid.NewGuid():N}";
        var family = new Family
        {
            Id = Guid.NewGuid(),
            PrimaryBeneficiaryUserId = beneficiaryUserId,
            HeadFullNameEnc = "enc-head",
            AddressEnc = "enc-address",
            PhoneEnc = "enc-phone",
            Governorate = "Cairo",
            CreatedAt = DateTime.UtcNow
        };

        db.Families.Add(family);
        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = family.Id,
            CreatedByUserId = "seed-officer",
            Status = CaseStatus.Verified,
            CurrentSubmissionCycleId = submissionCycleId
        });
        db.CaseApprovals.Add(new CaseApproval
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ActorId = "seed-manager",
            Step = CaseApprovalStep.Eligibility,
            Decision = CaseApprovalDecision.Approved,
            SubmissionCycleId = closureCycleMismatch ? Guid.NewGuid() : submissionCycleId,
            DecidedAt = DateTime.UtcNow
        });
        db.Set<ScoreResult>().Add(new ScoreResult
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            PriorityScore = 60m,
            PriorityBand = "High",
            CalculatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return (caseId, beneficiaryUserId);
    }

    private async Task SeedFundsAsync(decimal amount)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.LedgerEntries.Add(LedgerEntry.Create(
            LedgerEntryType.Donation, amount, Guid.NewGuid(), null, null, DateTime.UtcNow));
        await db.SaveChangesAsync();
    }
}
