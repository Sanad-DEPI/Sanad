using SANAD.Domain.Entities;

namespace SANAD.Application.Features.Documents;

public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Document>> ListByCaseAsync(Guid caseId, CancellationToken cancellationToken = default);

    /// <summary>Number of current documents after accounting for replacement history.</summary>
    Task<int> CountCurrentByCaseAsync(Guid caseId, CancellationToken cancellationToken = default);

    Task<bool> IsFamilyMemberInCaseAsync(Guid caseId, Guid familyMemberId, CancellationToken cancellationToken = default);

    Task AddAsync(Document document, CancellationToken cancellationToken = default);

    Task UpdateAsync(Document document, CancellationToken cancellationToken = default);
}