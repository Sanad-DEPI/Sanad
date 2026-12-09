using SANAD.Application.Features.Audit;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using Xunit;

namespace SANAD.UnitTests.Features.Module5;

public sealed class AuditTrailTests
{
    private sealed class RecordingAuditLogService : IAuditLogService
    {
        public List<RecordAuditEntryCommand> Commands { get; } = [];

        public Task<AuditLogDto> AppendAsync(RecordAuditEntryCommand command, CancellationToken ct = default)
        {
            Commands.Add(command);
            return Task.FromResult(new AuditLogDto(
                Guid.NewGuid(), command.UserId, command.Action, command.EntityName,
                command.EntityId, command.OldValue, command.NewValue, DateTime.UtcNow));
        }

        public Task<IReadOnlyList<AuditLogDto>> QueryAsync(AuditLogQuery query, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<AuditLogDto>>([]);
    }

    [Fact]
    public async Task Record_StoresActorActionEntityAndOutcomeOnly()
    {
        var log = new RecordingAuditLogService();
        var trail = new AuditTrail(log);
        var familyId = Guid.NewGuid();

        await trail.RecordAsync("actor-id", AuditActions.FamilyIdentityViewed, AuditEntityNames.Family,
            familyId.ToString(), AppRoles.Manager);

        var command = Assert.Single(log.Commands);
        Assert.Equal("actor-id", command.UserId);
        Assert.Equal(AuditActions.FamilyIdentityViewed, command.Action);
        Assert.Equal(AuditEntityNames.Family, command.EntityName);
        Assert.Equal(familyId.ToString(), command.EntityId);
        Assert.Null(command.OldValue);
        Assert.Equal("{\"outcome\":\"Manager\"}", command.NewValue);
    }

    [Fact]
    public async Task Record_RejectsEmailAddressAsEntityIdentifier()
    {
        var log = new RecordingAuditLogService();
        var trail = new AuditTrail(log);

        await Assert.ThrowsAsync<ArgumentException>(() => trail.RecordAsync(
            "actor-id", AuditActions.CaseCreated, AuditEntityNames.Case, "someone@example.com"));

        Assert.Empty(log.Commands);
    }

    [Fact]
    public async Task Record_RequiresActionAndEntityName()
    {
        var log = new RecordingAuditLogService();
        var trail = new AuditTrail(log);

        await Assert.ThrowsAsync<ArgumentException>(() => trail.RecordAsync(
            "actor-id", " ", AuditEntityNames.Case, Guid.NewGuid().ToString()));
        await Assert.ThrowsAsync<ArgumentException>(() => trail.RecordAsync(
            "actor-id", AuditActions.CaseCreated, " ", Guid.NewGuid().ToString()));

        Assert.Empty(log.Commands);
    }

    [Fact]
    public async Task Record_OmitsOutcomeWhenItIsBlank()
    {
        var log = new RecordingAuditLogService();
        var trail = new AuditTrail(log);

        await trail.RecordAsync("actor-id", AuditActions.CaseCreated, AuditEntityNames.Case,
            Guid.NewGuid().ToString());

        Assert.Null(Assert.Single(log.Commands).NewValue);
    }
}
