namespace SANAD.Domain.Entities;

public sealed class Report
{
    public Guid Id { get; set; }
    public required string GeneratedById { get; set; }
    public required string ReportType { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public required string FilePath { get; set; }
    public required string FileHash { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedById { get; set; }

    public bool HasValidSoftDeleteState() => IsDeleted ? DeletedAt.HasValue : DeletedAt is null;
}
