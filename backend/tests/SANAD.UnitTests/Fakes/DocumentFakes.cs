using SANAD.Application.Common;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Documents;
using SANAD.Domain.Entities;

namespace SANAD.UnitTests.Fakes;

/// <summary>
/// Fake Module 1 service. Only GetCaseByIdAsync is used by Module 2; the rest throw.
/// </summary>
public sealed class FakeCaseService : ICaseService
{
    public string? Status { get; set; } = "Draft";
    public bool Allowed { get; set; } = true;

    public Task<ApiResponse<CaseDto>> GetCaseByIdAsync(Guid caseId, string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (!Allowed)
        {
            return Task.FromResult(ApiResponse<CaseDto>.Fail("You are not authorized to view this case."));
        }

        return Task.FromResult(ApiResponse<CaseDto>.Ok(new CaseDto { Id = caseId, Status = Status! }));
    }

    public Task<ApiResponse<CaseDto>> CreateCaseAsync(string userId, CreateCaseRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApiResponse<IReadOnlyList<CaseDto>>> GetMyCasesAsync(string userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApiResponse<IReadOnlyList<CaseDto>>> GetAllCasesAsync(string userId, IReadOnlyCollection<string> roles, int page, int pageSize, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApiResponse<CaseDto>> SubmitCaseAsync(Guid caseId, string userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApiResponse<CaseDto>> UpdateSurveyAsync(Guid caseId, string userId, IReadOnlyCollection<string> roles, UpdateCaseSurveyRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApiResponse<CaseDto>> RecordApprovalAsync(Guid caseId, string actorId, IReadOnlyCollection<string> roles, string step, string decision, CaseDecisionRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApiResponse<CaseDto>> ReturnToDraftAsync(Guid caseId, string userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApiResponse<CaseDto>> WithdrawCaseAsync(Guid caseId, string userId, CaseDecisionRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApiResponse<CaseDto>> CloseAfterFinalPayoutAsync(Guid caseId, string actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task PauseActiveCaseForFamilyAsync(Guid familyId, string actorId, string reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task ResumePausedCaseForFamilyAsync(Guid familyId, string actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}

public sealed class FakeDocumentRepository : IDocumentRepository
{
    private readonly List<Document> _items = [];

    public IReadOnlyList<Document> Items => _items;

    public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.FirstOrDefault(d => d.Id == id && !d.IsDeleted));

    public Task<IReadOnlyList<Document>> ListByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Document>>(_items.Where(d => d.CaseId == caseId && !d.IsDeleted).ToList());

    public Task<int> CountCurrentByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Count(d =>
            d.CaseId == caseId &&
            !d.IsDeleted &&
            !_items.Any(replacement => replacement.ReplacesDocumentId == d.Id && !replacement.IsDeleted)));

    public Task<bool> IsFamilyMemberInCaseAsync(Guid caseId, Guid familyMemberId, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);

    public Task AddAsync(Document document, CancellationToken cancellationToken = default)
    {
        _items.Add(document);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Document document, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

public sealed class FakeFileStorage : IFileStorage
{
    public int SavedCount { get; private set; }

    public Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
    {
        SavedCount++;
        return Task.FromResult($"{Guid.NewGuid():N}{extension}");
    }

    public Stream Open(string relativePath) => new MemoryStream([1, 2, 3]);
}