using SANAD.Domain.Constants;

namespace SANAD.Domain.Entities;

public sealed class Case
{
    public Guid Id { get; set; }

    public Guid FamilyId { get; set; }

    public Family? Family { get; set; }

    /// <summary>
    /// The user who created the case. ERD previously named this CreatedByOfficerId;
    /// renamed by approved contract change.
    /// </summary>
    public required string CreatedByUserId { get; set; }

    public required string Status { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public Guid? CurrentSubmissionCycleId { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public int PausedDays { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletedById { get; set; }

    public CaseSurvey? Survey { get; set; }

    public ICollection<CaseStatusHistory> StatusHistory { get; set; } = new List<CaseStatusHistory>();

    public ICollection<CaseApproval> Approvals { get; set; } = new List<CaseApproval>();
}
