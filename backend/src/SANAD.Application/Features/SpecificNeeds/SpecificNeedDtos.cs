using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.SpecificNeeds;

/// <summary>Created and priced by the Field Officer (decision 11: Description max 1000, Category max 100).</summary>
public sealed class CreateSpecificNeedRequest
{
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Category { get; init; } = string.Empty;

    [Range(0.01d, 1000000000d)]
    public decimal EstimatedPrice { get; init; }
}

/// <summary>Document Reviewer decision on partial assistance (FR-DOC-10). Reason is always required.</summary>
public sealed class PartialAssistanceRequest
{
    public bool Suitable { get; init; }

    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Reason { get; init; } = string.Empty;
}

/// <summary>
/// Need as returned to the Document Reviewer. Requirements FR-ROLE-8 and Section 4.3 forbid
/// needs-assessment, financial, allocation and payout data for this role, so this view has no
/// estimated price, funded amount or funding status. The exact remaining field set is
/// UNRESOLVED — REQUIRES DECISION.
/// </summary>
public sealed record ReviewerSpecificNeedDto(
    Guid Id,
    Guid CaseId,
    string Description,
    string Category,
    bool? PartialAssistanceSuitable,
    string? PartialAssistanceReason,
    DateTime CreatedAt);

/// <summary>Need as returned to callers. Contains no identity data.</summary>
public sealed record SpecificNeedDto(
    Guid Id,
    Guid CaseId,
    string Description,
    string Category,
    decimal EstimatedPrice,
    decimal FundedAmount,
    string Status,
    bool? PartialAssistanceSuitable,
    string? PartialAssistanceReason,
    DateTime CreatedAt);