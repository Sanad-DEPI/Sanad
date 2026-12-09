using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Payouts;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Payouts;

public class PayoutServiceTests
{
    private const string Manager = "manager-1";
    private const string Auditor = "auditor-1";
    private const string Treasurer = "treasurer-1";

    private readonly FakePayoutRepository _payouts = new();
    private readonly FakeCaseRepository _cases = new();
    private readonly FakeScoreResultRepository _scores = new();
    private readonly ICaseService _caseService;
    private readonly PayoutCaseServiceFake _caseControl;
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
    private readonly PayoutService _service;

    public PayoutServiceTests()
    {
        (_caseService, _caseControl) = PayoutCaseServiceFake.Create();
        _service = new PayoutService(_payouts, _cases, _caseService, _scores, new PayoutOptions(), _time);
    }

    private Guid SeedCase(string status = CaseStatus.Verified, bool eligibilityApproved = true, bool scored = true)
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

        if (scored)
        {
            _scores.Results.Add(new ScoreResult
            {
                Id = Guid.NewGuid(),
                CaseId = caseEntity.Id,
                PriorityScore = 60m,
                PriorityBand = "High",
                CalculatedAt = _time.GetUtcNow().UtcDateTime
            });
        }

        return caseEntity.Id;
    }

    private void SeedFunds(decimal amount) =>
        _payouts.Ledger.Add(LedgerEntry.Create(
            LedgerEntryType.Donation, amount, Guid.NewGuid(), null, null, _time.GetUtcNow().UtcDateTime));

    private async Task<PayoutDto> CreateAsync(Guid caseId, decimal amount = 1000m, bool isFinal = false)
    {
        var result = await _service.CreateAsync(
            Manager, new CreatePayoutRequest { CaseId = caseId, Amount = amount, Method = "Bank", IsFinal = isFinal });
        Assert.True(result.Succeeded, result.Message ?? "create failed");
        return result.Data!;
    }

    private async Task<PayoutDto> AuditedAsync(Guid caseId, decimal amount = 1000m, bool isFinal = false)
    {
        var created = await CreateAsync(caseId, amount, isFinal);
        await _service.AuthorizeAsync(created.Id, Manager, new AuthorizePayoutRequest());
        var audited = await _service.ApproveAuditAsync(created.Id, Auditor, new PayoutDecisionRequest());
        Assert.True(audited.Succeeded, audited.Message ?? "audit failed");
        return audited.Data!;
    }

    [Fact]
    public async Task Create_ForEligibleCase_ReturnsRequestedPayout()
    {
        var result = await _service.CreateAsync(
            Manager, new CreatePayoutRequest { CaseId = SeedCase(), Amount = 1500m, Method = "cash" });

        Assert.True(result.Succeeded);
        Assert.Equal("Requested", result.Data!.Status);
        Assert.Equal("Cash", result.Data.Method);
        Assert.Equal(1500m, result.Data.Amount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(6001)]
    public async Task Create_RejectsAmountsOutsideTheLimit(int amount)
    {
        var result = await _service.CreateAsync(
            Manager, new CreatePayoutRequest { CaseId = SeedCase(), Amount = amount, Method = "Bank" });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Create_AllowsExactlyTheMaximum()
    {
        var result = await _service.CreateAsync(
            Manager, new CreatePayoutRequest { CaseId = SeedCase(), Amount = 6000m, Method = "Bank" });

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("Cheque")]
    [InlineData("1")]
    [InlineData("")]
    public async Task Create_RejectsUnknownMethod(string method)
    {
        var result = await _service.CreateAsync(
            Manager, new CreatePayoutRequest { CaseId = SeedCase(), Amount = 100m, Method = method });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Create_RejectsUnknownCase()
    {
        var result = await _service.CreateAsync(
            Manager, new CreatePayoutRequest { CaseId = Guid.NewGuid(), Amount = 100m, Method = "Bank" });

        Assert.False(result.Succeeded);
        Assert.Contains("not found", result.Message!);
    }

    [Fact]
    public async Task Create_RejectsCaseThatIsNotVerified()
    {
        var result = await _service.CreateAsync(
            Manager,
            new CreatePayoutRequest { CaseId = SeedCase(CaseStatus.PendingReview), Amount = 100m, Method = "Bank" });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Create_RejectsVerifiedCaseWithoutApprovedEligibility()
    {
        var result = await _service.CreateAsync(
            Manager,
            new CreatePayoutRequest { CaseId = SeedCase(eligibilityApproved: false), Amount = 100m, Method = "Bank" });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Create_IsBlockedWhileAnotherPayoutForTheCaseIsOpen()
    {
        var caseId = SeedCase();
        await CreateAsync(caseId);

        var second = await _service.CreateAsync(
            Manager, new CreatePayoutRequest { CaseId = caseId, Amount = 200m, Method = "Bank" });

        Assert.False(second.Succeeded);
        Assert.Contains("in progress", second.Message!);
    }

    [Fact]
    public async Task FullChain_ExecutesAndWritesAPositivePayoutLedgerEntry()
    {
        SeedFunds(10000m);
        var audited = await AuditedAsync(SeedCase(), 2500m);

        var executed = await _service.ExecuteAsync(audited.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX-7" });

        Assert.True(executed.Succeeded, executed.Message ?? "execute failed");
        Assert.Equal("Executed", executed.Data!.Status);
        Assert.Equal("TRX-7", executed.Data.Reference);
        Assert.Equal(3, executed.Data.Approvals.Count);

        var entry = _payouts.Ledger.Single(item => item.EntryType == LedgerEntryType.Payout);
        Assert.Equal(2500m, entry.Amount);
        Assert.Equal(audited.Id, entry.PayoutId);
        Assert.Equal(7500m, await _payouts.GetAvailableBalanceAsync());
    }

    [Fact]
    public async Task Execute_IsRejectedWhenFundsAreNotEnough()
    {
        SeedFunds(500m);
        var audited = await AuditedAsync(SeedCase(), 1000m);

        var executed = await _service.ExecuteAsync(audited.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX" });

        Assert.False(executed.Succeeded);
        Assert.Contains("Insufficient", executed.Message!);
        Assert.Equal(0, _payouts.Ledger.Count(item => item.EntryType == LedgerEntryType.Payout));
        Assert.Equal(PayoutStatus.AuditApproved, _payouts.Payouts.Single().Status);
    }

    [Fact]
    public async Task AllocationsDoNotReserveMoney()
    {
        SeedFunds(1000m);
        _payouts.Ledger.Add(LedgerEntry.Create(
            LedgerEntryType.Allocation, 900m, null, Guid.NewGuid(), null, _time.GetUtcNow().UtcDateTime));

        Assert.Equal(1000m, await _payouts.GetAvailableBalanceAsync());
    }

    [Fact]
    public async Task NextPayout_IsAllowedOnlyThirtyDaysAfterTheLastExecution()
    {
        SeedFunds(20000m);
        var caseId = SeedCase();
        var first = await AuditedAsync(caseId);
        await _service.ExecuteAsync(first.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX-1" });
        var request = new CreatePayoutRequest { CaseId = caseId, Amount = 500m, Method = "Bank" };

        _time.Advance(TimeSpan.FromDays(29));
        var tooEarly = await _service.CreateAsync(Manager, request);
        Assert.False(tooEarly.Succeeded);
        Assert.Contains("allowed on or after", tooEarly.Message!);

        _time.Advance(TimeSpan.FromDays(1));
        var onTime = await _service.CreateAsync(Manager, request);
        Assert.True(onTime.Succeeded, onTime.Message ?? "create failed");
    }

    [Fact]
    public async Task Audit_IsRejectedWhenAnotherPayoutWasExecutedInsideThePeriod()
    {
        var caseId = SeedCase();
        var created = await CreateAsync(caseId);
        await _service.AuthorizeAsync(created.Id, Manager, new AuthorizePayoutRequest());
        _payouts.Payouts.Add(new Payout
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            Amount = 100m,
            Status = PayoutStatus.Executed,
            Method = PayoutMethod.Bank,
            CreatedAt = _time.GetUtcNow().UtcDateTime,
            ExecutedAt = _time.GetUtcNow().UtcDateTime.AddDays(-5)
        });

        var audit = await _service.ApproveAuditAsync(created.Id, Auditor, new PayoutDecisionRequest());

        Assert.False(audit.Succeeded);
    }

    [Fact]
    public async Task Authorize_CanLowerTheAmount_ButNotAboveTheLimit()
    {
        var created = await CreateAsync(SeedCase(), 5000m);

        var tooHigh = await _service.AuthorizeAsync(created.Id, Manager, new AuthorizePayoutRequest { Amount = 6500m });
        Assert.False(tooHigh.Succeeded);

        var lowered = await _service.AuthorizeAsync(created.Id, Manager, new AuthorizePayoutRequest { Amount = 3200m });
        Assert.True(lowered.Succeeded);
        Assert.Equal(3200m, lowered.Data!.Amount);
        Assert.Equal("Authorized", lowered.Data.Status);
    }

    [Fact]
    public async Task AuditorReturn_NeedsAReason_AndGoesBackToTheManager()
    {
        var created = await CreateAsync(SeedCase(), 5000m);
        await _service.AuthorizeAsync(created.Id, Manager, new AuthorizePayoutRequest());

        var noReason = await _service.ReturnAuditAsync(created.Id, Auditor, new PayoutDecisionRequest());
        Assert.False(noReason.Succeeded);

        var returned = await _service.ReturnAuditAsync(
            created.Id, Auditor, new PayoutDecisionRequest { Comment = "Amount is too high" });
        Assert.True(returned.Succeeded);
        Assert.Equal("Returned", returned.Data!.Status);

        var reauthorized = await _service.AuthorizeAsync(
            created.Id, Manager, new AuthorizePayoutRequest { Amount = 3000m });
        Assert.True(reauthorized.Succeeded, reauthorized.Message ?? "reauthorize failed");
        Assert.Equal("Authorized", reauthorized.Data!.Status);
        Assert.Equal(3000m, reauthorized.Data.Amount);
    }

    [Fact]
    public async Task OneUser_CannotAuthorizeAndAuditTheSamePayout()
    {
        var created = await CreateAsync(SeedCase());
        await _service.AuthorizeAsync(created.Id, "same-user", new AuthorizePayoutRequest());

        var audit = await _service.ApproveAuditAsync(created.Id, "same-user", new PayoutDecisionRequest());

        Assert.False(audit.Succeeded);
        Assert.Contains("more than one approval step", audit.Message!);
    }

    [Fact]
    public async Task FailedTransfer_IsRetriedOnTheSameAuditedPayout()
    {
        SeedFunds(5000m);
        var audited = await AuditedAsync(SeedCase(), 1200m);

        var failed = await _service.MarkFailedAsync(audited.Id, Treasurer);
        Assert.Equal("Failed", failed.Data!.Status);

        var retried = await _service.RetryAsync(audited.Id, Treasurer);
        Assert.Equal("AuditApproved", retried.Data!.Status);
        Assert.Equal(1200m, retried.Data.Amount);

        var executed = await _service.ExecuteAsync(audited.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX-9" });
        Assert.True(executed.Succeeded, executed.Message ?? "execute failed");
        Assert.Equal("Executed", executed.Data!.Status);
    }

    [Fact]
    public async Task UnknownPayout_ReturnsNotFound()
    {
        var result = await _service.GetByIdAsync(Guid.NewGuid());

        Assert.False(result.Succeeded);
        Assert.Contains("not found", result.Message!);
    }

    [Fact]
    public async Task Execute_OnAPayoutThatWasNotAudited_IsRejectedWithoutLedgerEntry()
    {
        SeedFunds(5000m);
        var created = await CreateAsync(SeedCase());

        var executed = await _service.ExecuteAsync(created.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX" });

        Assert.False(executed.Succeeded);
        Assert.Equal(0, _payouts.Ledger.Count(item => item.EntryType == LedgerEntryType.Payout));
    }

    [Fact]
    public async Task Audit_IsRejectedWhenTheCaseHasNoScore()
    {
        var created = await CreateAsync(SeedCase(scored: false));
        await _service.AuthorizeAsync(created.Id, Manager, new AuthorizePayoutRequest());

        var audit = await _service.ApproveAuditAsync(created.Id, Auditor, new PayoutDecisionRequest());

        Assert.False(audit.Succeeded);
        Assert.Contains("no score", audit.Message!);
    }

    [Fact]
    public async Task FinalPayout_ClosesTheCaseAfterExecution()
    {
        SeedFunds(5000m);
        var caseId = SeedCase();
        var audited = await AuditedAsync(caseId, 1000m, isFinal: true);

        var executed = await _service.ExecuteAsync(audited.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX-F" });

        Assert.True(executed.Succeeded, executed.Message ?? "execute failed");
        Assert.True(executed.Data!.IsFinal);
        Assert.Equal(1, _caseControl.Closed.Count);
        Assert.Equal(caseId, _caseControl.Closed[0].CaseId);
        Assert.Equal(Treasurer, _caseControl.Closed[0].ActorId);
    }

    [Fact]
    public async Task NormalPayout_DoesNotCloseTheCase()
    {
        SeedFunds(5000m);
        var audited = await AuditedAsync(SeedCase(), 1000m);

        await _service.ExecuteAsync(audited.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX-N" });

        Assert.Equal(0, _caseControl.Closed.Count);
    }

    [Fact]
    public async Task FailedCaseClosure_CanBeRetriedWithoutExecutingPayoutAgain()
    {
        SeedFunds(5000m);
        _caseControl.CloseSucceeds = false;
        var audited = await AuditedAsync(SeedCase(), 1000m, isFinal: true);

        var executed = await _service.ExecuteAsync(audited.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX-X" });

        Assert.True(executed.Succeeded);
        Assert.Equal("Executed", executed.Data!.Status);
        Assert.Contains("could not be closed", executed.Message!);
        Assert.Single(_payouts.Ledger.Where(entry => entry.EntryType == LedgerEntryType.Payout));

        _caseControl.CloseSucceeds = true;
        var retry = await _service.ExecuteAsync(
            audited.Id,
            Treasurer,
            new ExecutePayoutRequest { Reference = "TRX-X" });

        Assert.True(retry.Succeeded);
        Assert.Null(retry.Message);
        Assert.Equal(PayoutStatus.Executed, _payouts.Payouts.Single().Status);
        Assert.Equal(3, _payouts.Payouts.Single().Approvals.Count);
        Assert.Single(_payouts.Ledger.Where(entry => entry.EntryType == LedgerEntryType.Payout));
        Assert.Equal(2, _caseControl.Closed.Count);
    }

    [Fact]
    public async Task Manager_CanMarkThePayoutAsFinalWhenAuthorizing()
    {
        var created = await CreateAsync(SeedCase());
        Assert.False(created.IsFinal);

        var authorized = await _service.AuthorizeAsync(
            created.Id, Manager, new AuthorizePayoutRequest { IsFinal = true });

        Assert.True(authorized.Data!.IsFinal);
    }

    [Fact]
    public async Task ConflictingChange_IsReportedAndNothingIsExecuted()
    {
        SeedFunds(5000m);
        var audited = await AuditedAsync(SeedCase(), 1000m);
        _payouts.FailNextSaveWithConcurrency = true;

        var executed = await _service.ExecuteAsync(audited.Id, Treasurer, new ExecutePayoutRequest { Reference = "TRX-C" });

        Assert.False(executed.Succeeded);
        Assert.Contains("changed by someone else", executed.Message!);
        Assert.Equal(0, _caseControl.Closed.Count);
    }
}
