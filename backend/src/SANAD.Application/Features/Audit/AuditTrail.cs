using SANAD.Domain.Constants;

namespace SANAD.Application.Features.Audit;

/// <summary>
/// Single durable path for application audit events. It forwards to the existing AUDITLOG writer
/// (<c>IAuditLogService</c>) so there is exactly one logging mechanism, and it never accepts
/// free-form values: callers can only attach a short outcome token. Passwords, tokens, National
/// IDs, and document contents therefore have no field to travel in.
/// </summary>
public interface IAuditTrail
{
    Task RecordAsync(
        string? actorId,
        string action,
        string entityName,
        string entityId,
        string? outcome = null,
        CancellationToken ct = default);
}

public sealed class AuditTrail(Module5.IAuditLogService auditLog) : IAuditTrail
{
    public Task RecordAsync(
        string? actorId,
        string action,
        string entityName,
        string entityId,
        string? outcome = null,
        CancellationToken ct = default)
    {
        RequireToken(action, nameof(action));
        RequireToken(entityName, nameof(entityName));
        RequireIdentifier(entityId, nameof(entityId));

        var newValue = string.IsNullOrWhiteSpace(outcome)
            ? null
            : "{\"outcome\":\"" + Escape(outcome.Trim()) + "\"}";

        return auditLog.AppendAsync(
            new Module5.RecordAuditEntryCommand(
                string.IsNullOrWhiteSpace(actorId) ? null : actorId.Trim(),
                action,
                entityName,
                entityId.Trim(),
                null,
                newValue),
            ct);
    }

    private static void RequireToken(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 100)
            throw new ArgumentException("A short audit token is required.", paramName);
    }

    private static void RequireIdentifier(string value, string paramName)
    {
        // '@' guards against an e-mail address being recorded instead of an identifier.
        if (string.IsNullOrWhiteSpace(value) || value.Length > 450 || value.Contains('@'))
            throw new ArgumentException("A valid entity identifier is required.", paramName);
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
