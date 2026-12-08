using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using Xunit;

namespace SANAD.Domain.Tests.Module5;

public sealed class Module5DomainTests
{
    [Theory]
    [InlineData(NotificationType.DonationImpact, true, false, false, false)]
    [InlineData(NotificationType.PayoutImpact, false, true, false, false)]
    [InlineData(NotificationType.CaseStatus, false, false, true, false)]
    [InlineData(NotificationType.SpecificNeedCovered, false, false, false, true)]
    [InlineData(NotificationType.MonthlyReminder, false, false, false, false)]
    public void NotificationType_RequiresExactlyItsMappedReference(string type, bool donation, bool payout, bool @case, bool need)
    {
        var row = new NotificationOutbox { UserId = "u1", Type = type, Channel = NotificationChannel.Email,
            Subject = "subject", Body = "body", DonationId = donation ? Guid.NewGuid() : null,
            PayoutId = payout ? Guid.NewGuid() : null, CaseId = @case ? Guid.NewGuid() : null,
            SpecificNeedId = need ? Guid.NewGuid() : null };
        Assert.True(row.HasValidReferencesForType());
    }

    [Fact]
    public void Notification_RejectsUnrelatedReference()
    {
        var row = new NotificationOutbox { UserId = "u1", Type = NotificationType.DonationImpact,
            Channel = NotificationChannel.Email, Subject = "s", Body = "b", DonationId = Guid.NewGuid(), CaseId = Guid.NewGuid() };
        Assert.False(row.HasValidReferencesForType());
    }

    [Fact]
    public void MonthlyReminder_RejectsAnyBusinessReference()
    {
        var row = new NotificationOutbox { UserId = "u1", Type = NotificationType.MonthlyReminder,
            Channel = NotificationChannel.Sms, Subject = "s", Body = "b", PayoutId = Guid.NewGuid() };
        Assert.False(row.HasValidReferencesForType());
    }

    [Fact]
    public void Report_SoftDeleteStateRequiresTimestampOnlyWhenDeleted()
    {
        var report = new Report { GeneratedById = "u1", ReportType = "T", PeriodStart = new(2026, 1, 1),
            PeriodEnd = new(2026, 1, 31), FilePath = "p", FileHash = "h", CreatedAt = DateTime.UtcNow };
        Assert.True(report.HasValidSoftDeleteState());
        report.IsDeleted = true;
        Assert.False(report.HasValidSoftDeleteState());
        report.DeletedAt = DateTime.UtcNow;
        Assert.True(report.HasValidSoftDeleteState());
    }
}
