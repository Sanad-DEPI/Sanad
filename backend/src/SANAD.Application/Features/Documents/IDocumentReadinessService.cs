using SANAD.Domain.Entities;

namespace SANAD.Application.Features.Documents;

public interface IDocumentReadinessService
{
    Task<IReadOnlyList<string>> GetMissingRequirementsAsync(
        Guid caseId,
        Guid familyId,
        CaseSurvey survey,
        bool requireVerified,
        CancellationToken cancellationToken = default);
}
