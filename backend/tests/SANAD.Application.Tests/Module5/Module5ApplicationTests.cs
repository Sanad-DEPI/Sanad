using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using Xunit;

namespace SANAD.Application.Tests.Module5;

public sealed class Module5ApplicationTests
{
    private sealed class FakeStore : IModule5Store
    {
        public List<AuditLog> Audits { get; } = [];
        public List<NotificationOutbox> Notifications { get; } = [];
        public List<Report> Reports { get; } = [];
        public Task AddAuditLogAsync(AuditLog entry, CancellationToken ct) { Audits.Add(entry); return Task.CompletedTask; }
        public Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(string? entityName, string? entityId, int take, CancellationToken ct) => Task.FromResult<IReadOnlyList<AuditLog>>(Audits);
        public Task AddNotificationAsync(NotificationOutbox notification, CancellationToken ct) { Notifications.Add(notification); return Task.CompletedTask; }
        public Task<IReadOnlyList<NotificationOutbox>> GetNotificationsAsync(string? status, int take, CancellationToken ct) => Task.FromResult<IReadOnlyList<NotificationOutbox>>(Notifications);
        public Task AddReportAsync(Report report, CancellationToken ct) { Reports.Add(report); return Task.CompletedTask; }
        public Task<Report?> GetReportByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Reports.Find(x => x.Id == id));
        public Task<IReadOnlyList<Report>> GetReportsAsync(int take, CancellationToken ct) => Task.FromResult<IReadOnlyList<Report>>(Reports);
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private static (FakeStore Store, StaffAuditWriter Writer) Staff()
    {
        var store = new FakeStore();
        return (store, new StaffAuditWriter(new AuditLogService(store, TimeProvider.System)));
    }

    [Fact]
    public async Task StaffWriter_RecordsTheFourEvents()
    {
        var (store, writer) = Staff();
        await writer.AccountCreatedAsync("actor", "target", AppRoles.FieldOfficer);
        await writer.RoleChangedAsync("actor", "target", [AppRoles.FieldOfficer], [AppRoles.Manager]);
        await writer.DeactivatedAsync("actor", "target");
        await writer.ActivatedAsync("actor", "target");

        Assert.Equal(4, store.Audits.Count);
        Assert.Equal("StaffAccountCreated,StaffRoleChanged,StaffDeactivated,StaffActivated", string.Join(",", store.Audits.Select(x => x.Action)));
        Assert.True(store.Audits.All(x => x.UserId == "actor" && x.EntityId == "target" && x.EntityName == "IdentityUser" && x.At != default));
        Assert.Equal("{\"roles\":[\"FieldOfficer\"]}", store.Audits[1].OldValue);
        Assert.Equal("{\"roles\":[\"Manager\"]}", store.Audits[1].NewValue);
        Assert.Equal("{\"isActive\":false}", store.Audits[2].NewValue);
    }

    [Theory]
    [InlineData("Passw0rd!")]
    [InlineData("someone@example.com")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.payload.signature")]
    [InlineData(AppRoles.SuperAdmin)]
    [InlineData(AppRoles.Beneficiary)]
    [InlineData(AppRoles.Donor)]
    public async Task StaffWriter_RejectsNonStaffRoleValues(string value)
    {
        var (store, writer) = Staff();
        await Assert.ThrowsAsync<ArgumentException>(() => writer.AccountCreatedAsync("actor", "target", value));
        Assert.Equal(0, store.Audits.Count);
    }

    [Fact]
    public async Task StaffWriter_RejectsRoleChangeWithDisallowedRole()
    {
        var (store, writer) = Staff();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            writer.RoleChangedAsync("actor", "target", [AppRoles.Manager], [AppRoles.SuperAdmin]));
        Assert.Equal(0, store.Audits.Count);
    }

    [Fact]
    public async Task StaffWriter_RejectsEmailOrMissingUserId()
    {
        var (store, writer) = Staff();
        await Assert.ThrowsAsync<ArgumentException>(() => writer.ActivatedAsync("actor", "someone@example.com"));
        await Assert.ThrowsAsync<ArgumentException>(() => writer.ActivatedAsync(" ", "target"));
        Assert.Equal(0, store.Audits.Count);
    }

    [Fact]
    public async Task Enqueue_RejectsMismatchedReference()
    {
        var store = new FakeStore();
        var service = new NotificationOutboxService(store, TimeProvider.System);
        var request = new EnqueueNotificationRequest
        {
            UserId = "u1",
            Type = NotificationType.MonthlyReminder,
            Channel = NotificationChannel.Email,
            Subject = "تذكير شهري",
            Body = "يرجى متابعة الحساب",
            CaseId = Guid.NewGuid()
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.EnqueueAsync(request));
        Assert.Equal(0, store.Notifications.Count);
    }

    [Fact]
    public async Task Enqueue_KeepsArabicTextAndStartsQueued()
    {
        var service = new NotificationOutboxService(new FakeStore(), TimeProvider.System);
        var result = await service.EnqueueAsync(new EnqueueNotificationRequest
        {
            UserId = "u1",
            Type = NotificationType.MonthlyReminder,
            Channel = NotificationChannel.Sms,
            Subject = "تذكير شهري بالمتابعة",
            Body = "نذكركم بمراجعة البيانات"
        });

        Assert.Equal("تذكير شهري بالمتابعة", result.Subject);
        Assert.Equal("نذكركم بمراجعة البيانات", result.Body);
        Assert.Equal(NotificationStatus.Queued, result.Status);
    }

    [Fact]
    public async Task Append_RejectsOverLongValue()
    {
        var service = new AuditLogService(new FakeStore(), TimeProvider.System);
        await Assert.ThrowsAsync<ArgumentException>(() => service.AppendAsync(new RecordAuditEntryCommand("u1", "A", "E", "1", null, new string('x', 4001))));
    }

    [Fact]
    public async Task SoftDelete_KeepsRowAndStampsIt_OnlyOnce()
    {
        var store = new FakeStore();
        var service = new ReportService(store, TimeProvider.System);
        var report = await service.RegisterGeneratedReportAsync("u1", new CreateReportRecordRequest { ReportType = "T", PeriodStart = new(2026, 1, 1), PeriodEnd = new(2026, 1, 31), FilePath = "p", FileHash = "h" });

        Assert.True(await service.SoftDeleteAsync(report.Id, "u2"));
        Assert.False(await service.SoftDeleteAsync(report.Id, "u2"));
        Assert.Equal(1, store.Reports.Count);
        Assert.True(store.Reports[0].IsDeleted && store.Reports[0].HasValidSoftDeleteState());
        Assert.Equal("u2", store.Reports[0].DeletedById);
    }
}
