using SANAD.Domain.Constants;

namespace SANAD.Domain.Entities;

/// <summary>
/// A proof document uploaded for a case. The file itself is stored outside the
/// web root; only its path and hash are kept here. Soft-deleted, never physically deleted.
/// </summary>
public sealed class Document
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public Guid? FamilyMemberId { get; set; }
    public Guid? ReplacesDocumentId { get; set; }

    /// <summary>ID, BirthCert, Income, Medical, or Housing (values from the approved ERD).</summary>
    public string Type { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;
    public string FileHash { get; set; } = string.Empty;

    public string UploadedById { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }

    /// <summary>
    /// Proof-level status: Draft, PendingReview, Verified, or Rejected (approved scoring decision 15).
    /// Separate from CASE.Status. Only the latest state is stored here.
    /// </summary>
    public string Status { get; set; } = DocumentStatus.Draft;

    /// <summary>The Document Reviewer who verified or rejected the document.</summary>
    public string? ReviewedById { get; set; }
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Required when the document is rejected.</summary>
    public string? RejectionReason { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedById { get; set; }
}