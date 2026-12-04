namespace SANAD.Domain.Entities;

/// <summary>Generic append-only audit record. EntityId is intentionally not a business FK.</summary>
public sealed class AuditLog
{
    public Guid Id { get; set; }
    public string? UserId { get; set; }
    public required string Action { get; set; }
    public required string EntityName { get; set; }
    public required string EntityId { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime At { get; set; }
}
