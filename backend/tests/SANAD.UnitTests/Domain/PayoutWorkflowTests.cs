using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Exceptions;

namespace SANAD.UnitTests.Domain;

public class PayoutWorkflowTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc);

    private static Payout NewPayout(decimal amount = 1000m) =>
        Payout.Create(Guid.NewGuid(), amount, PayoutMethod.Bank, Now);

    private static Payout AuditApproved()
    {
        var payout = NewPayout();
        payout.Authorize("manager", null, Now);
        payout.ApproveAudit("auditor", null, Now);
        return payout;
    }

    [Fact]
    public void Create_StartsAsRequested()
    {
        var payout = NewPayout(250m);

        Assert.Equal(PayoutStatus.Requested, payout.Status);
        Assert.Equal(250m, payout.Amount);
    }

    [Fact]
    public void Create_RejectsNonPositiveAmount()
    {
        Assert.Throws<PayoutRuleViolationException>(() => NewPayout(0m));
        Assert.Throws<PayoutRuleViolationException>(() => NewPayout(-5m));
    }

    [Fact]
    public void ApprovedChain_ReachesExecuted()
    {
        var payout = AuditApproved();

        payout.Execute("treasurer", "TRX-1", Now);

        Assert.Equal(PayoutStatus.Executed, payout.Status);
        Assert.Equal("TRX-1", payout.Reference);
        Assert.Equal(Now, payout.ExecutedAt);
        Assert.Equal(3, payout.Approvals.Count);
    }

    [Fact]
    public void Authorize_CanLowerTheAmount()
    {
        var payout = NewPayout(5000m);

        payout.Authorize("manager", 3000m, Now);

        Assert.Equal(3000m, payout.Amount);
    }

    [Fact]
    public void Steps_CannotBeSkippedOrRepeatedOutOfOrder()
    {
        Assert.Throws<PayoutRuleViolationException>(() => NewPayout().ApproveAudit("auditor", null, Now));
        Assert.Throws<PayoutRuleViolationException>(() => NewPayout().Execute("treasurer", "TRX", Now));
        Assert.Throws<PayoutRuleViolationException>(() => AuditApproved().Authorize("manager2", null, Now));
        Assert.Throws<PayoutRuleViolationException>(() => AuditApproved().ApproveAudit("auditor2", null, Now));
    }

    [Fact]
    public void Return_RequiresAReason()
    {
        var payout = NewPayout();
        payout.Authorize("manager", null, Now);

        Assert.Throws<PayoutRuleViolationException>(() => payout.ReturnToManager("auditor", "  ", Now));
        Assert.Equal(PayoutStatus.Authorized, payout.Status);
    }

    [Fact]
    public void ReturnedPayout_GoesBackToTheManager_AndRestartsTheChain()
    {
        var payout = NewPayout(5000m);
        payout.Authorize("manager", null, Now);
        payout.ReturnToManager("auditor", "Amount too high", Now);
        Assert.Equal(PayoutStatus.Returned, payout.Status);

        payout.Authorize("manager", 3500m, Now);

        Assert.Equal(PayoutStatus.Authorized, payout.Status);
        Assert.Equal(3500m, payout.Amount);
    }

    [Fact]
    public void Execute_RequiresAReference()
    {
        var payout = AuditApproved();

        Assert.Throws<PayoutRuleViolationException>(() => payout.Execute("treasurer", " ", Now));
        Assert.Equal(PayoutStatus.AuditApproved, payout.Status);
    }

    [Fact]
    public void OneUser_CannotHoldTwoDifferentSteps()
    {
        var payout = NewPayout();
        payout.Authorize("same-user", null, Now);

        Assert.Throws<PayoutRuleViolationException>(() => payout.ApproveAudit("same-user", null, Now));
        Assert.Throws<PayoutRuleViolationException>(() => payout.ReturnToManager("same-user", "reason", Now));
    }

    [Fact]
    public void FailedTransfer_CanBeRetriedOnTheSameAuditedPayout()
    {
        var payout = AuditApproved();

        payout.MarkFailed("treasurer");
        Assert.Equal(PayoutStatus.Failed, payout.Status);

        payout.Retry("treasurer");
        Assert.Equal(PayoutStatus.AuditApproved, payout.Status);
        Assert.Equal(1000m, payout.Amount);
    }

    [Fact]
    public void FailAndRetry_AreOnlyAllowedFromTheRightStatus()
    {
        Assert.Throws<PayoutRuleViolationException>(() => NewPayout().MarkFailed("treasurer"));
        Assert.Throws<PayoutRuleViolationException>(() => AuditApproved().Retry("treasurer"));
    }

    [Fact]
    public void FinalFlag_CanBeSetOnCreate_AndChangedByTheManager()
    {
        var payout = Payout.Create(Guid.NewGuid(), 500m, PayoutMethod.Cash, Now, isFinal: true);
        Assert.True(payout.IsFinal);

        payout.Authorize("manager", null, Now, isFinal: false);

        Assert.False(payout.IsFinal);
    }

    [Fact]
    public void EveryStateChange_ReplacesTheConcurrencyStamp()
    {
        var payout = NewPayout();
        var stamps = new List<Guid> { payout.ConcurrencyStamp };

        payout.Authorize("manager", null, Now);
        stamps.Add(payout.ConcurrencyStamp);
        payout.ApproveAudit("auditor", null, Now);
        stamps.Add(payout.ConcurrencyStamp);
        payout.MarkFailed("treasurer");
        stamps.Add(payout.ConcurrencyStamp);
        payout.Retry("treasurer");
        stamps.Add(payout.ConcurrencyStamp);
        payout.Execute("treasurer", "TRX", Now);
        stamps.Add(payout.ConcurrencyStamp);

        Assert.Equal(stamps.Count, stamps.Distinct().Count());
    }
}
