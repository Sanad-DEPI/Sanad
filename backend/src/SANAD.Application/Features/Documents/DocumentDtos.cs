using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Documents;

/// <summary>Document metadata returned to callers. FilePath is never exposed.</summary>
public sealed record DocumentDto(
    Guid Id,
    Guid CaseId,
    Guid? FamilyMemberId,
    Guid? ReplacesDocumentId,
    string Type,
    string Status,
    string FileHash,
    string UploadedById,
    DateTime UploadedAt,
    string? ReviewedById,
    DateTime? ReviewedAt,
    string? RejectionReason);

public sealed class RejectDocumentRequest
{
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Reason { get; init; } = string.Empty;
}

/// <summary>File content opened for download. The caller disposes the stream.</summary>
public sealed record DocumentFileResult(Stream Content, string ContentType, string FileName);