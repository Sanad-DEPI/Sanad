using System.Security.Cryptography;
using SANAD.Application.Common;
using SANAD.Application.Features.Cases;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;

namespace SANAD.Application.Features.Documents;

public interface IDocumentService
{
    Task<ApiResponse<DocumentDto>> UploadAsync(Guid caseId, string userId, IReadOnlyCollection<string> roles,
        string type, string fileName, Stream content, Guid? familyMemberId = null, Guid? replacesDocumentId = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<bool>> DeleteAsync(Guid documentId, string userId, IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<IReadOnlyList<DocumentDto>>> ListAsync(Guid caseId, string userId, IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<DocumentDto>> VerifyAsync(Guid documentId, string reviewerId, IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<DocumentDto>> RejectAsync(Guid documentId, string reviewerId, IReadOnlyCollection<string> roles,
        string reason, CancellationToken cancellationToken = default);

    Task<ApiResponse<DocumentFileResult>> OpenAsync(Guid documentId, string userId, IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Document upload, review and download (requirements FR-DOC-1..9, approved decisions 15 and 17).
/// Case access always goes through Module 1's ICaseService; Module 2 never re-implements it.
/// </summary>
public sealed class DocumentService(
    ICaseService cases,
    IDocumentRepository documents,
    IFileStorage storage,
    TimeProvider timeProvider) : IDocumentService
{
    private const int MaxBytes = 5 * 1024 * 1024;
    private const int MaxActiveDocuments = 10;

    private static readonly HashSet<string> AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];

    public async Task<ApiResponse<DocumentDto>> UploadAsync(
        Guid caseId, string userId, IReadOnlyCollection<string> roles,
        string type, string fileName, Stream content, Guid? familyMemberId = null, Guid? replacesDocumentId = null,
        CancellationToken cancellationToken = default)
    {
        if (!roles.Contains(AppRoles.Beneficiary))
        {
            return ApiResponse<DocumentDto>.Fail("Only the beneficiary can upload documents.");
        }

        if (!DocumentType.All.Contains(type))
        {
            return ApiResponse<DocumentDto>.Fail("Invalid document type.");
        }

        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return ApiResponse<DocumentDto>.Fail("Only PDF, JPG or PNG files are allowed.");
        }

        // Beneficiary access = own family's case only (enforced by Module 1).
        var caseResult = await cases.GetCaseByIdAsync(caseId, userId, roles, cancellationToken);
        if (!caseResult.Succeeded || caseResult.Data is null)
        {
            return ApiResponse<DocumentDto>.Fail(caseResult.Message ?? "Case not found.");
        }

        // Approved decision: uploads only while the case is Draft.
        if (caseResult.Data.Status != CaseStatus.Draft)
        {
            return ApiResponse<DocumentDto>.Fail("Documents can be uploaded only while the case is in Draft.");
        }

        var requiresFamilyMember = type is DocumentType.Id or DocumentType.BirthCert;
        if (requiresFamilyMember != familyMemberId.HasValue)
        {
            return ApiResponse<DocumentDto>.Fail(
                requiresFamilyMember
                    ? "ID and BirthCert documents must be linked to a family member."
                    : "Income, Medical and Housing documents cannot be linked to a family member.");
        }

        if (familyMemberId.HasValue &&
            !await documents.IsFamilyMemberInCaseAsync(caseId, familyMemberId.Value, cancellationToken))
        {
            return ApiResponse<DocumentDto>.Fail("The selected family member does not belong to this case.");
        }

        var caseDocuments = await documents.ListByCaseAsync(caseId, cancellationToken);
        var currentDocuments = caseDocuments
            .Where(document =>
                document.Type == type &&
                document.FamilyMemberId == familyMemberId)
            .OrderByDescending(document => document.UploadedAt)
            .ThenByDescending(document => document.Id)
            .ToList();
        var latest = currentDocuments.FirstOrDefault();

        if (latest is null && replacesDocumentId.HasValue)
        {
            return ApiResponse<DocumentDto>.Fail("The document selected for replacement is not current.");
        }

        if (latest is not null &&
            (!replacesDocumentId.HasValue ||
             replacesDocumentId.Value != latest.Id ||
             latest.Status != DocumentStatus.Rejected))
        {
            return ApiResponse<DocumentDto>.Fail(
                latest.Status == DocumentStatus.Rejected
                    ? "A rejected document must be explicitly selected for replacement."
                    : "A document of this type already exists for the selected subject.");
        }

        if (replacesDocumentId.HasValue &&
            caseDocuments.Any(document => document.ReplacesDocumentId == replacesDocumentId))
        {
            return ApiResponse<DocumentDto>.Fail("The selected document has already been replaced.");
        }

        if (!replacesDocumentId.HasValue &&
            await documents.CountCurrentByCaseAsync(caseId, cancellationToken) >= MaxActiveDocuments)
        {
            return ApiResponse<DocumentDto>.Fail($"A case cannot have more than {MaxActiveDocuments} documents.");
        }

        // Read at most MaxBytes + 1 so oversized files are rejected without loading them fully.
        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > MaxBytes)
            {
                return ApiResponse<DocumentDto>.Fail("The file is larger than 5 MB.");
            }
        }

        if (buffer.Length == 0)
        {
            return ApiResponse<DocumentDto>.Fail("The file is empty.");
        }

        var bytes = buffer.ToArray();
        if (!MatchesSignature(bytes, extension))
        {
            return ApiResponse<DocumentDto>.Fail("The file content does not match its type.");
        }

        var hash = Convert.ToHexString(SHA256.HashData(bytes));

        string path;
        using (var toSave = new MemoryStream(bytes))
        {
            path = await storage.SaveAsync(toSave, extension, cancellationToken);
        }

        var document = new Document
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            FamilyMemberId = familyMemberId,
            ReplacesDocumentId = replacesDocumentId,
            Type = type,
            FilePath = path,
            FileHash = hash,
            UploadedById = userId,
            UploadedAt = timeProvider.GetUtcNow().UtcDateTime,
            Status = DocumentStatus.Draft
        };

        await documents.AddAsync(document, cancellationToken);
        return ApiResponse<DocumentDto>.Ok(ToDto(document));
    }

    public async Task<ApiResponse<bool>> DeleteAsync(
        Guid documentId, string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (!roles.Contains(AppRoles.Beneficiary))
        {
            return ApiResponse<bool>.Fail("Only the beneficiary can delete documents.");
        }

        var document = await documents.GetByIdAsync(documentId, cancellationToken);
        if (document is null)
        {
            return ApiResponse<bool>.Fail("Document not found.");
        }

        var access = await cases.GetCaseByIdAsync(document.CaseId, userId, roles, cancellationToken);
        if (!access.Succeeded || access.Data is null)
        {
            return ApiResponse<bool>.Fail(access.Message ?? "Not authorized.");
        }

        if (access.Data.Status != CaseStatus.Draft)
        {
            return ApiResponse<bool>.Fail("Documents can be deleted only while the case is in Draft.");
        }

        document.IsDeleted = true;
        document.DeletedAt = timeProvider.GetUtcNow().UtcDateTime;
        document.DeletedById = userId;

        await documents.UpdateAsync(document, cancellationToken);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<IReadOnlyList<DocumentDto>>> ListAsync(
        Guid caseId, string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var access = await cases.GetCaseByIdAsync(caseId, userId, roles, cancellationToken);
        if (!access.Succeeded)
        {
            return ApiResponse<IReadOnlyList<DocumentDto>>.Fail(access.Message ?? "Not authorized.");
        }

        var list = await documents.ListByCaseAsync(caseId, cancellationToken);
        return ApiResponse<IReadOnlyList<DocumentDto>>.Ok(list.Select(ToDto).ToList());
    }

    public Task<ApiResponse<DocumentDto>> VerifyAsync(
        Guid documentId, string reviewerId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default) =>
        ReviewAsync(documentId, reviewerId, roles, DocumentStatus.Verified, null, cancellationToken);

    public async Task<ApiResponse<DocumentDto>> RejectAsync(
        Guid documentId, string reviewerId, IReadOnlyCollection<string> roles, string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return ApiResponse<DocumentDto>.Fail("A rejection reason is required.");
        }

        return await ReviewAsync(documentId, reviewerId, roles, DocumentStatus.Rejected, reason.Trim(), cancellationToken);
    }

    public async Task<ApiResponse<DocumentFileResult>> OpenAsync(
        Guid documentId, string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var document = await documents.GetByIdAsync(documentId, cancellationToken);
        if (document is null)
        {
            return ApiResponse<DocumentFileResult>.Fail("Document not found.");
        }

        // Decision 4: Manager may access case/document status through case endpoints only,
        // not raw document file content.
        if (roles.Contains(AppRoles.Manager))
        {
            return ApiResponse<DocumentFileResult>.Fail("Managers are not authorized to access raw document files.");
        }

        var access = await cases.GetCaseByIdAsync(document.CaseId, userId, roles, cancellationToken);
        if (!access.Succeeded)
        {
            return ApiResponse<DocumentFileResult>.Fail(access.Message ?? "Not authorized.");
        }

        var extension = Path.GetExtension(document.FilePath).ToLowerInvariant();
        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg"
        };

        var stream = storage.Open(document.FilePath);
        return ApiResponse<DocumentFileResult>.Ok(
            new DocumentFileResult(stream, contentType, $"{document.Type}-{document.Id}{extension}"));
    }

    private async Task<ApiResponse<DocumentDto>> ReviewAsync(
        Guid documentId, string reviewerId, IReadOnlyCollection<string> roles,
        string newStatus, string? reason, CancellationToken cancellationToken)
    {
        if (!roles.Contains(AppRoles.DocumentReviewer))
        {
            return ApiResponse<DocumentDto>.Fail("Only the document reviewer can review documents.");
        }

        var document = await documents.GetByIdAsync(documentId, cancellationToken);
        if (document is null)
        {
            return ApiResponse<DocumentDto>.Fail("Document not found.");
        }

        // Module 1 decides whether this reviewer may see the case (PendingReview or Verified only).
        var access = await cases.GetCaseByIdAsync(document.CaseId, reviewerId, roles, cancellationToken);
        if (!access.Succeeded || access.Data is null)
        {
            return ApiResponse<DocumentDto>.Fail(access.Message ?? "Not authorized.");
        }

        if (access.Data.Status != CaseStatus.PendingReview)
        {
            return ApiResponse<DocumentDto>.Fail("Documents can be reviewed only while the case is PendingReview.");
        }

        if (document.Status is not (DocumentStatus.Draft or DocumentStatus.PendingReview))
        {
            return ApiResponse<DocumentDto>.Fail("This document was already reviewed.");
        }

        var caseDocuments = await documents.ListByCaseAsync(document.CaseId, cancellationToken);
        var latestDocument = caseDocuments
            .Where(item => item.Type == document.Type && item.FamilyMemberId == document.FamilyMemberId)
            .OrderByDescending(item => item.UploadedAt)
            .ThenByDescending(item => item.Id)
            .FirstOrDefault();
        if (latestDocument?.Id != document.Id)
        {
            return ApiResponse<DocumentDto>.Fail("Only the latest document submission can be reviewed.");
        }

        document.Status = newStatus;
        document.ReviewedById = reviewerId;
        document.ReviewedAt = timeProvider.GetUtcNow().UtcDateTime;
        document.RejectionReason = reason;

        await documents.UpdateAsync(document, cancellationToken);
        return ApiResponse<DocumentDto>.Ok(ToDto(document));
    }

    private static bool MatchesSignature(byte[] b, string extension) => extension switch
    {
        ".pdf" => b.Length >= 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46,
        ".png" => b.Length >= 4 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47,
        _ => b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF
    };

    private static DocumentDto ToDto(Document d) =>
        new(d.Id, d.CaseId, d.FamilyMemberId, d.ReplacesDocumentId, d.Type, d.Status, d.FileHash, d.UploadedById, d.UploadedAt,
            d.ReviewedById, d.ReviewedAt, d.RejectionReason);
}