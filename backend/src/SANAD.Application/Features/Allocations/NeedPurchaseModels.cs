using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Allocations;

public sealed class CreateNeedPurchaseRequest
{
    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal Amount { get; set; }

    public IReadOnlyList<NeedPurchaseSourceRequest>? Sources { get; set; }
}

public sealed class NeedPurchaseSourceRequest
{
    [Required]
    public Guid AllocationId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal Amount { get; set; }
}

public sealed class CompleteNeedPurchaseRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Reference { get; set; } = string.Empty;
}

public sealed record NeedPurchaseDto(
    Guid Id,
    Guid CaseId,
    Guid NeedId,
    decimal Amount,
    string Status,
    DateTime RequestedAt,
    DateTime? PurchasedAt,
    string? Reference);

public sealed record AvailableAllocationBalance(
    Guid AllocationId,
    decimal RemainingAmount,
    DateTime AllocatedAt);
