using SANAD.Application.Features.Cases;
using SANAD.Domain.Entities;

namespace SANAD.UnitTests.Fakes;

internal sealed class FakeCaseRepository : ICaseRepository
{
    public List<Case> Cases { get; } = [];

    public Task<Case?> GetByIdAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default) =>
        Task.FromResult(Cases.FirstOrDefault(item => item.Id == id));

    public Task<IReadOnlyList<Case>> GetByFamilyIdAsync(Guid familyId, bool includeDetails = true, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Case>>(Cases.Where(item => item.FamilyId == familyId).ToList());

    public Task<IReadOnlyList<Case>> GetAllAsync(int page, int pageSize, bool includeDetails = true, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Case>>(Cases.ToList());

    public Task<IReadOnlyList<Case>> GetByStatusesAsync(IReadOnlyCollection<string> statuses, int page, int pageSize, bool includeDetails = true, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Case>>(Cases.Where(item => statuses.Contains(item.Status)).ToList());

    public Task<bool> HasOpenCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default, Guid? excludedCaseId = null) =>
        Task.FromResult(false);

    public Task<Case?> GetOpenCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default) =>
        Task.FromResult<Case?>(null);

    public Task<Case?> GetPausedCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default) =>
        Task.FromResult<Case?>(null);

    public Task AddAsync(Case caseEntity, CancellationToken cancellationToken = default)
    {
        Cases.Add(caseEntity);
        return Task.CompletedTask;
    }

    public Task AddApprovalAsync(CaseApproval approval, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task AddStatusHistoryAsync(CaseStatusHistory history, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
