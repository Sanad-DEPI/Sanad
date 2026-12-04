using System.Text.Json;
using SANAD.Domain.Constants;

namespace SANAD.Application.Features.Module5;

/// <summary>Stable action identifiers for staff administration events (FR-ROLE-12).</summary>
public static class StaffAuditActions
{
    public const string StaffAccountCreated = "StaffAccountCreated";
    public const string StaffRoleChanged = "StaffRoleChanged";
    public const string StaffActivated = "StaffActivated";
    public const string StaffDeactivated = "StaffDeactivated";
}

/// <summary>
/// Writes the four staff events. The signatures accept only Identity user IDs and
/// approved role names, so passwords, tokens and e-mails have no field to travel in.
/// </summary>
public interface IStaffAuditWriter
{
    Task AccountCreatedAsync(string actorId, string targetUserId, string role, CancellationToken ct = default);
    Task RoleChangedAsync(string actorId, string targetUserId, IReadOnlyCollection<string> oldRoles, IReadOnlyCollection<string> newRoles, CancellationToken ct = default);
    Task ActivatedAsync(string actorId, string targetUserId, CancellationToken ct = default);
    Task DeactivatedAsync(string actorId, string targetUserId, CancellationToken ct = default);
}

public sealed class StaffAuditWriter(IAuditLogService auditLog) : IStaffAuditWriter
{
    public const string EntityName = "ApplicationUser";

    public Task AccountCreatedAsync(string actorId, string targetUserId, string role, CancellationToken ct = default)
    {
        RequireRole(role, nameof(role));
        if (AppRoles.PublicRegistration.Contains(role, StringComparer.Ordinal))
            throw new ArgumentException("A staff account requires a staff role.", nameof(role));
        return WriteAsync(StaffAuditActions.StaffAccountCreated, actorId, targetUserId, null, Serialize(new { roles = new[] { role } }), ct);
    }

    public Task RoleChangedAsync(string actorId, string targetUserId, IReadOnlyCollection<string> oldRoles, IReadOnlyCollection<string> newRoles, CancellationToken ct = default) =>
        WriteAsync(StaffAuditActions.StaffRoleChanged, actorId, targetUserId,
            Roles(oldRoles, nameof(oldRoles)), Roles(newRoles, nameof(newRoles)), ct);

    public Task ActivatedAsync(string actorId, string targetUserId, CancellationToken ct = default) =>
        WriteAsync(StaffAuditActions.StaffActivated, actorId, targetUserId,
            Serialize(new { isActive = false }), Serialize(new { isActive = true }), ct);

    public Task DeactivatedAsync(string actorId, string targetUserId, CancellationToken ct = default) =>
        WriteAsync(StaffAuditActions.StaffDeactivated, actorId, targetUserId,
            Serialize(new { isActive = true }), Serialize(new { isActive = false }), ct);

    private Task WriteAsync(string action, string actorId, string targetUserId, string? oldValue, string? newValue, CancellationToken ct)
    {
        RequireUserId(actorId, nameof(actorId));
        RequireUserId(targetUserId, nameof(targetUserId));
        return auditLog.AppendAsync(new RecordAuditEntryCommand(actorId, action, EntityName, targetUserId, oldValue, newValue), ct);
    }

    private static string Roles(IReadOnlyCollection<string> roles, string name)
    {
        ArgumentNullException.ThrowIfNull(roles, name);
        foreach (var role in roles) RequireRole(role, name);
        return Serialize(new { roles = roles.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray() });
    }

    private static void RequireRole(string role, string name)
    {
        if (!AppRoles.All.Contains(role, StringComparer.Ordinal))
            throw new ArgumentException("Unknown role name.", name);
    }

    private static void RequireUserId(string id, string name)
    {
        // '@' guards against an e-mail or user name being passed instead of the Identity ID.
        if (string.IsNullOrWhiteSpace(id) || id.Length > 450 || id.Contains('@'))
            throw new ArgumentException("An Identity user ID is required.", name);
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value);
}
