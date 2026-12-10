using SANAD.Application.Features.Documents;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Documents;

public class DocumentServiceTests
{
    private static readonly string[] Beneficiary = [AppRoles.Beneficiary];
    private static readonly string[] Reviewer = [AppRoles.DocumentReviewer];

    private readonly FakeCaseService _cases = new();
    private readonly FakeDocumentRepository _documents = new();
    private readonly FakeFileStorage _storage = new();
    private readonly DocumentService _service;
    private readonly Guid _caseId = Guid.NewGuid();

    public DocumentServiceTests()
    {
        _service = new DocumentService(_cases, _documents, _storage, TimeProvider.System);
    }

    private static MemoryStream Pdf(int extraBytes = 0)
    {
        var bytes = new byte[10 + extraBytes];
        bytes[0] = 0x25; bytes[1] = 0x50; bytes[2] = 0x44; bytes[3] = 0x46;
        return new MemoryStream(bytes);
    }

    [Fact]
    public async Task Upload_ValidPdf_SavesDraftDocumentWithHash()
    {
        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Income, "a.pdf", Pdf());

        Assert.True(result.Succeeded);
        Assert.Equal(DocumentStatus.Draft, result.Data!.Status);
        Assert.Equal(64, result.Data.FileHash.Length);
        Assert.Single(_documents.Items);
        Assert.Equal(1, _storage.SavedCount);
    }

    [Fact]
    public async Task Upload_IdProofRequiresAValidFamilyMemberLink()
    {
        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Id, "id.pdf", Pdf());

        Assert.False(result.Succeeded);
        Assert.Empty(_documents.Items);
        Assert.Equal(0, _storage.SavedCount);
    }

    [Fact]
    public async Task Upload_RejectedDocumentReplacementPreservesHistoryAndCurrentCount()
    {
        var rejectedId = await SeedDocumentAsync(DocumentStatus.Rejected);
        var rejected = _documents.Items.Single();
        rejected.Type = DocumentType.Income;

        var result = await _service.UploadAsync(
            _caseId,
            "u1",
            Beneficiary,
            DocumentType.Income,
            "income.pdf",
            Pdf(),
            replacesDocumentId: rejectedId);

        Assert.True(result.Succeeded);
        Assert.Equal(rejectedId, result.Data!.ReplacesDocumentId);
        Assert.Equal(2, _documents.Items.Count);
        Assert.Equal(1, await _documents.CountCurrentByCaseAsync(_caseId));
        Assert.Equal(1, _storage.SavedCount);
    }

    [Fact]
    public async Task Upload_RejectedDocumentCannotBeReplacedWithoutExplicitSelection()
    {
        await SeedDocumentAsync(DocumentStatus.Rejected);
        _documents.Items.Single().Type = DocumentType.Income;

        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Income, "income.pdf", Pdf());

        Assert.False(result.Succeeded);
        Assert.Single(_documents.Items);
        Assert.Equal(0, _storage.SavedCount);
    }

    [Fact]
    public async Task Upload_NonBeneficiary_IsRejected()
    {
        var result = await _service.UploadAsync(_caseId, "u1", Reviewer, DocumentType.Income, "a.pdf", Pdf());

        Assert.False(result.Succeeded);
        Assert.Empty(_documents.Items);
    }

    [Fact]
    public async Task Upload_CaseNotDraft_IsRejected()
    {
        _cases.Status = "PendingReview";

        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Income, "a.pdf", Pdf());

        Assert.False(result.Succeeded);
        Assert.Empty(_documents.Items);
    }

    [Fact]
    public async Task Delete_DraftBeneficiary_SoftDeletesAndRecordsActor()
    {
        var id = await SeedDocumentAsync();

        var result = await _service.DeleteAsync(id, "u1", Beneficiary);

        Assert.True(result.Succeeded);
        Assert.True(result.Data);
        var deleted = Assert.Single(_documents.Items);
        Assert.True(deleted.IsDeleted);
        Assert.Equal("u1", deleted.DeletedById);
        Assert.NotNull(deleted.DeletedAt);
        Assert.Null(await _documents.GetByIdAsync(id));
    }

    [Fact]
    public async Task Delete_NonBeneficiaryOrNonDraftCase_IsRejected()
    {
        var id = await SeedDocumentAsync();

        var reviewerResult = await _service.DeleteAsync(id, "rev1", Reviewer);
        Assert.False(reviewerResult.Succeeded);
        Assert.False(_documents.Items.Single().IsDeleted);

        _cases.Status = "PendingReview";
        var beneficiaryResult = await _service.DeleteAsync(id, "u1", Beneficiary);
        Assert.False(beneficiaryResult.Succeeded);
        Assert.False(_documents.Items.Single().IsDeleted);
    }

    [Fact]
    public async Task Upload_NoAccessToCase_IsRejected()
    {
        _cases.Allowed = false;

        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Income, "a.pdf", Pdf());

        Assert.False(result.Succeeded);
        Assert.Equal(0, _storage.SavedCount);
    }

    [Fact]
    public async Task Upload_InvalidType_IsRejected()
    {
        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, "Passport", "a.pdf", Pdf());

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Upload_DisallowedExtension_IsRejected()
    {
        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Income, "a.exe", Pdf());

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Upload_FileOver5Mb_IsRejected()
    {
        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Income, "a.pdf", Pdf(5 * 1024 * 1024));

        Assert.False(result.Succeeded);
        Assert.Equal(0, _storage.SavedCount);
    }

    [Fact]
    public async Task Upload_WrongSignature_IsRejected()
    {
        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Income, "a.pdf", new MemoryStream([1, 2, 3, 4, 5]));

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Upload_MoreThanTenDocuments_IsRejected()
    {
        for (var i = 0; i < 10; i++)
        {
            await _documents.AddAsync(new Document { Id = Guid.NewGuid(), CaseId = _caseId });
        }

        var result = await _service.UploadAsync(_caseId, "u1", Beneficiary, DocumentType.Income, "a.pdf", Pdf());

        Assert.False(result.Succeeded);
    }

    private async Task<Guid> SeedDocumentAsync(string status = DocumentStatus.Draft)
    {
        var id = Guid.NewGuid();
        await _documents.AddAsync(new Document { Id = id, CaseId = _caseId, Status = status, FilePath = "x.pdf" });
        return id;
    }

    [Fact]
    public async Task Verify_PendingReviewCase_MarksVerified()
    {
        _cases.Status = "PendingReview";
        var id = await SeedDocumentAsync();

        var result = await _service.VerifyAsync(id, "rev1", Reviewer);

        Assert.True(result.Succeeded);
        Assert.Equal(DocumentStatus.Verified, result.Data!.Status);
        Assert.Equal("rev1", result.Data.ReviewedById);
    }

    [Fact]
    public async Task Verify_NonReviewer_IsRejected()
    {
        _cases.Status = "PendingReview";
        var id = await SeedDocumentAsync();

        var result = await _service.VerifyAsync(id, "u1", Beneficiary);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Verify_CaseNotPendingReview_IsRejected()
    {
        _cases.Status = "Verified";
        var id = await SeedDocumentAsync();

        var result = await _service.VerifyAsync(id, "rev1", Reviewer);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Verify_AlreadyReviewed_IsRejected()
    {
        _cases.Status = "PendingReview";
        var id = await SeedDocumentAsync(DocumentStatus.Verified);

        var result = await _service.VerifyAsync(id, "rev1", Reviewer);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Reject_WithoutReason_IsRejected()
    {
        _cases.Status = "PendingReview";
        var id = await SeedDocumentAsync();

        var result = await _service.RejectAsync(id, "rev1", Reviewer, "  ");

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Reject_WithReason_StoresReason()
    {
        _cases.Status = "PendingReview";
        var id = await SeedDocumentAsync();

        var result = await _service.RejectAsync(id, "rev1", Reviewer, " blurry ");

        Assert.True(result.Succeeded);
        Assert.Equal(DocumentStatus.Rejected, result.Data!.Status);
        Assert.Equal("blurry", result.Data.RejectionReason);
    }

    [Fact]
    public async Task Verify_UnknownDocument_Fails()
    {
        var result = await _service.VerifyAsync(Guid.NewGuid(), "rev1", Reviewer);

        Assert.False(result.Succeeded);
    }
}