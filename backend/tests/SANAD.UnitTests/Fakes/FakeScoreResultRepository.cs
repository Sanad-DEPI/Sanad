using SANAD.Application.Features.Scoring;
using SANAD.Domain.Entities;

namespace SANAD.UnitTests.Fakes;

internal sealed class FakeScoreResultRepository : IScoreResultRepository
{
    public List<ScoreResult> Results { get; } = [];

    public Task<ScoreResult?> GetLatestByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Results.Where(item => item.CaseId == caseId).OrderByDescending(item => item.CalculatedAt).FirstOrDefault());

    public Task AddAsync(ScoreResult result, CancellationToken cancellationToken = default)
    {
        Results.Add(result);
        return Task.CompletedTask;
    }
}
