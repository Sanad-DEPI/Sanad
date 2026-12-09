using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Payouts;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public sealed class PayoutsEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Anonymous_IsUnauthorized()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/payouts", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task EachEndpoint_IsLimitedToItsRole()
    {
        var manager = await TokenAsync(AppRoles.Manager);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var treasurer = await TokenAsync(AppRoles.Treasurer);
        var beneficiary = await TokenAsync(AppRoles.Beneficiary);
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Forbidden,
            (await SendAsync(HttpMethod.Post, "/api/payouts", treasurer, new { caseId = id, amount = 100, method = "Bank" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await SendAsync(HttpMethod.Post, $"/api/payouts/{id}/authorize", auditor, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await SendAsync(HttpMethod.Post, $"/api/payouts/{id}/audit/approve", manager, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await SendAsync(HttpMethod.Post, $"/api/payouts/{id}/execute", manager, new { reference = "TRX" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await SendAsync(HttpMethod.Get, "/api/payouts", beneficiary)).StatusCode);
    }

    [Fact]
    public async Task FullChain_ManagerAuditorTreasurer_ExecutesAndWritesLedger()
    {
        await SeedFundsAsync(10000m);
        var caseId = await SeedEligibleCaseAsync();
        var manager = await TokenAsync(AppRoles.Manager);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var treasurer = await TokenAsync(AppRoles.Treasurer);

        var createResponse = await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 2000, method = "Bank" });
        var created = (await ReadApiAsync<PayoutDto>(createResponse)).Data!;
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal("Requested", created.Status);

        var authorized = await Act(manager, created.Id, "authorize", new { amount = 1800 });
        Assert.Equal("Authorized", authorized.Status);
        Assert.Equal(1800m, authorized.Amount);

        var audited = await Act(auditor, created.Id, "audit/approve", new { comment = "Documents verified" });
        Assert.Equal("AuditApproved", audited.Status);

        var executed = await Act(treasurer, created.Id, "execute", new { reference = "TRX-100" });
        Assert.Equal("Executed", executed.Status);
        Assert.Equal("TRX-100", executed.Reference);
        Assert.Equal(3, executed.Approvals.Count);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ledger = await db.LedgerEntries.SingleAsync(entry => entry.PayoutId == created.Id);
        Assert.Equal(LedgerEntryType.Payout, ledger.EntryType);
        Assert.Equal(1800m, ledger.Amount);
    }

    [Fact]
    public async Task PayoutResponses_NeverContainFamilyIdentity()
    {
        var caseId = await SeedEligibleCaseAsync();
        var manager = await TokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 500, method = "Wallet" });
        var raw = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.Created, raw);
        Assert.False(raw.Contains("family", StringComparison.OrdinalIgnoreCase));
        Assert.False(raw.Contains("nationalId", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Amount_AboveTheLimit_IsRejected()
    {
        var caseId = await SeedEligibleCaseAsync();
        var manager = await TokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 6001, method = "Bank" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SecondPayout_IsRejectedWhileTheFirstIsOpen()
    {
        var caseId = await SeedEligibleCaseAsync();
        var manager = await TokenAsync(AppRoles.Manager);
        await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 500, method = "Bank" });

        var second = await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 500, method = "Bank" });

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task UnverifiedCase_CannotReceiveAPayout()
    {
        var caseId = await SeedEligibleCaseAsync(CaseStatus.PendingReview);
        var manager = await TokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 500, method = "Bank" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnknownPayout_ReturnsNotFound()
    {
        var manager = await TokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Get, $"/api/payouts/{Guid.NewGuid()}", manager);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Audit_IsRejectedWhenTheCaseHasNoScore()
    {
        var caseId = await SeedEligibleCaseAsync(scored: false);
        var manager = await TokenAsync(AppRoles.Manager);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var created = (await ReadApiAsync<PayoutDto>(
            await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 500, method = "Bank" }))).Data!;
        await Act(manager, created.Id, "authorize", new { });

        var audit = await SendAsync(HttpMethod.Post, $"/api/payouts/{created.Id}/audit/approve", auditor, new { });

        Assert.Equal(HttpStatusCode.BadRequest, audit.StatusCode);
    }

    [Fact]
    public async Task ExecutingTheFinalPayout_ClosesTheCase()
    {
        await SeedFundsAsync(10000m);
        var caseId = await SeedEligibleCaseAsync();
        var manager = await TokenAsync(AppRoles.Manager);
        var auditor = await TokenAsync(AppRoles.PayoutAuditor);
        var treasurer = await TokenAsync(AppRoles.Treasurer);
        var created = (await ReadApiAsync<PayoutDto>(
            await SendAsync(HttpMethod.Post, "/api/payouts", manager, new { caseId, amount = 700, method = "Bank", isFinal = true }))).Data!;
        Assert.True(created.IsFinal);
        await Act(manager, created.Id, "authorize", new { });
        await Act(auditor, created.Id, "audit/approve", new { });

        await Act(treasurer, created.Id, "execute", new { reference = "TRX-FINAL" });

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var caseEntity = await db.Cases.SingleAsync(item => item.Id == caseId);
        Assert.Equal(CaseStatus.Closed, caseEntity.Status);
    }

    private async Task<PayoutDto> Act(string token, Guid id, string action, object body)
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

    private async Task<Guid> SeedEligibleCaseAsync(string status = CaseStatus.Verified, bool scored = true)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var caseId = Guid.NewGuid();
        var submissionCycleId = Guid.NewGuid();

        db.Cases.Add(new Case
        {
            Id = caseId,
            FamilyId = Guid.NewGuid(),
            CreatedByUserId = "seed-officer",
            Status = status,
            CurrentSubmissionCycleId = submissionCycleId
        });
        db.CaseApprovals.Add(new CaseApproval
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ActorId = "seed-manager",
            Step = CaseApprovalStep.Eligibility,
            Decision = CaseApprovalDecision.Approved,
            SubmissionCycleId = submissionCycleId,
            DecidedAt = DateTime.UtcNow
        });

        if (scored)
        {
            db.Set<ScoreResult>().Add(new ScoreResult
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                PriorityScore = 60m,
                PriorityBand = "High",
                CalculatedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
        return caseId;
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