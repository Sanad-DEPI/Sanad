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
/// approved staff role names, so passwords, tokens and e-mails have no field to travel in.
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
    public const string EntityName = "IdentityUser";

    private static readonly HashSet<string> DisallowedRoles = new(StringComparer.Ordinal)
    {
        AppRoles.SuperAdmin,
        AppRoles.Beneficiary,
        AppRoles.Donor
    };

    public Task AccountCreatedAsync(string actorId, string targetUserId, string role, CancellationToken ct = default)
    {
        RequireApprovedStaffRole(role, nameof(role));
        return WriteAsync(
            StaffAuditActions.StaffAccountCreated,
            actorId,
            targetUserId,
            oldValue: null,
            newValue: Serialize(new { roles = new[] { role } }),
            ct);
    }

    public Task RoleChangedAsync(
        string actorId,
        string targetUserId,
        IReadOnlyCollection<string> oldRoles,
        IReadOnlyCollection<string> newRoles,
        CancellationToken ct = default) =>
        WriteAsync(
            StaffAuditActions.StaffRoleChanged,
            actorId,
            targetUserId,
            oldValue: FormatRoles(oldRoles, nameof(oldRoles)),
            newValue: FormatRoles(newRoles, nameof(newRoles)),
            ct);

    public Task ActivatedAsync(string actorId, string targetUserId, CancellationToken ct = default) =>
        WriteAsync(
            StaffAuditActions.StaffActivated,
            actorId,
            targetUserId,
            oldValue: Serialize(new { isActive = false }),
            newValue: Serialize(new { isActive = true }),
            ct);

    public Task DeactivatedAsync(string actorId, string targetUserId, CancellationToken ct = default) =>
        WriteAsync(
            StaffAuditActions.StaffDeactivated,
            actorId,
            targetUserId,
            oldValue: Serialize(new { isActive = true }),
            newValue: Serialize(new { isActive = false }),
            ct);

    private Task WriteAsync(
        string action,
        string actorId,
        string targetUserId,
        string? oldValue,
        string? newValue,
        CancellationToken ct)
    {
        RequireUserId(actorId, nameof(actorId));
        RequireUserId(targetUserId, nameof(targetUserId));
        return auditLog.AppendAsync(
            new RecordAuditEntryCommand(actorId, action, EntityName, targetUserId, oldValue, newValue),
            ct);
    }

    private static string FormatRoles(IReadOnlyCollection<string> roles, string paramName)
    {
        ArgumentNullException.ThrowIfNull(roles, paramName);
        if (roles.Count == 0)
            throw new ArgumentException("At least one approved staff role is required.", paramName);

        foreach (var role in roles)
            RequireApprovedStaffRole(role, paramName);

        var normalized = roles
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        return Serialize(new { roles = normalized });
    }

    private static void RequireApprovedStaffRole(string role, string paramName)
    {
        if (string.IsNullOrWhiteSpace(role) ||
            DisallowedRoles.Contains(role) ||
            !AppRoles.StaffAdministration.Contains(role, StringComparer.Ordinal))
        {
            throw new ArgumentException($"Role '{role}' is not an approved staff role.", paramName);
        }
    }

    private static void RequireUserId(string id, string paramName)
    {
        // '@' guards against an e-mail or user name being passed instead of the Identity ID.
        if (string.IsNullOrWhiteSpace(id) || id.Length > 450 || id.Contains('@'))
            throw new ArgumentException("A valid Identity user ID is required.", paramName);
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value);
}