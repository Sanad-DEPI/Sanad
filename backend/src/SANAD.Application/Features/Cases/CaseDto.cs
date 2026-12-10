using System.Text.Json.Serialization;

namespace SANAD.Application.Features.Cases;

/// <summary>
/// Role-projected case response. Fields not approved for the caller are omitted.
/// </summary>
public sealed class CaseDto
{
    public Guid Id { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FamilyId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CreatedByUserId { get; init; }

    public required string Status { get; init; }

    public DateTime? SubmittedAt { get; init; }

    public DateTime? VerifiedAt { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? FieldAssessmentApproved { get; init; }

    public int PausedDays { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CaseSurveyDto? Survey { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CaseApprovalDto>? Approvals { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CaseStatusHistoryDto>? StatusHistory { get; init; }
}
