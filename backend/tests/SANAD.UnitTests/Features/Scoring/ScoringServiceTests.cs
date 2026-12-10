using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Scoring;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Scoring;

public class ScoringServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeScoringRuleSetRepository _ruleSets = new();
    private readonly InMemoryScoreResults _results = new();

    private static Case VerifiedCase(int submittedDaysAgo = 30, int pausedDays = 0, int childrenInSchool = 3) =>
        new()
        {
            Id = Guid.NewGuid(),
            FamilyId = Guid.NewGuid(),
            CreatedByUserId = "user-1",
            Status = CaseStatus.Verified,
            SubmittedAt = Now.UtcDateTime.AddDays(-submittedDaysAgo),
            CurrentSubmissionCycleId = Guid.NewGuid(),
            PausedDays = pausedDays,
            Survey = new CaseSurvey
            {
                MonthlyIncome = 4000m,
                MonthlyRent = 800m,
                FamilySize = 4,
                HousingType = HousingType.Rented,
                ProviderStatus = "Widow",
                ChildrenUnder6 = 1,
                ChronicIllnessCount = 1,
                DisabilitySeverity = "Mild",
                MonthlyMedicalSpend = 600m,
                SchoolAgeChildren = 4,
                ChildrenInSchool = childrenInSchool,
                HomeCondition = "Poor"
            }
        };

    private Task AddActiveRuleSetAsync(string pointTablesJson = "{}") =>
        _ruleSets.AddDraftAsync(new ScoringRuleSet
        {
            Id = Guid.NewGuid(),
            Version = 1,
            WeightFinancial = 0.35m,
            WeightSocial = 0.25m,
            WeightHealth = 0.25m,
            WeightEducation = 0.15m,
            PovertyThreshold = 2000m,
            WaitLambda = 0.30m,
            WaitMaxDays = 60,
            BaseScoreThreshold = 50m,
            PointTablesJson = pointTablesJson,
            IsActive = true,
            ReviewedById = "auditor-1",
            ReviewedAt = Now.UtcDateTime,
            ReviewOutcome = ScoringReviewOutcome.Approved,
            ReviewComments = "Approved review",
            ActivatedById = "auditor-1",
            ActivatedAt = Now.UtcDateTime,
            CreatedById = "admin-1",
            CreatedAt = Now.UtcDateTime
        });

    private ScoringService CreateService(Case? caseEntity) =>
        new(new StubCaseRepository(caseEntity), _ruleSets, _results, new FixedTimeProvider(Now));

    [Fact]
    public async Task Calculate_VerifiedCase_ReturnsRoundedScoresAndBand()
    {
        await AddActiveRuleSetAsync();
        var caseEntity = VerifiedCase();

        var result = await CreateService(caseEntity).CalculateAsync(caseEntity.Id);

        // F = 60, S = 68, H = 43.75, E = 62.5, Base = 58.3125, W = 1.15, Priority = 67.059375
        Assert.NotNull(result);
        Assert.Equal(60.00m, result.FinancialScore);
        Assert.Equal(68.00m, result.SocialScore);
        Assert.Equal(43.75m, result.HealthScore);
        Assert.Equal(62.50m, result.EducationScore);
        Assert.Equal(58.31m, result.BaseScore);
        Assert.Equal(30, result.WaitDays);
        Assert.Equal(1.1500m, result.WaitFactor);
        Assert.Equal(67.06m, result.PriorityScore);
        Assert.Equal(PriorityBand.High, result.PriorityBand);
        Assert.Equal(EligibilityRecommendation.RecommendedEligible, result.EligibilityRecommendation);
        Assert.Equal(50m, result.EligibilityThreshold);
        Assert.Single(_results.Items);
    }

    [Fact]
    public async Task Calculate_SubtractsPausedDaysFromTheWait()
    {
        await AddActiveRuleSetAsync();
        var caseEntity = VerifiedCase(submittedDaysAgo: 40, pausedDays: 10);

        var result = await CreateService(caseEntity).CalculateAsync(caseEntity.Id);

        Assert.NotNull(result);
        Assert.Equal(30, result.WaitDays);
    }

    [Fact]
    public async Task Calculate_SameOutcomeTwice_DoesNotAddASecondRow()
    {
        await AddActiveRuleSetAsync();
        var caseEntity = VerifiedCase();
        var service = CreateService(caseEntity);

        var first = await service.CalculateAsync(caseEntity.Id);
        var second = await service.CalculateAsync(caseEntity.Id);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first.Id, second.Id);
        Assert.Single(_results.Items);
    }

    [Fact]
    public async Task Calculate_StoresTheInputsUsed()
    {
        await AddActiveRuleSetAsync();
        var caseEntity = VerifiedCase();

        await CreateService(caseEntity).CalculateAsync(caseEntity.Id);

        var stored = Assert.Single(_results.Items);
        Assert.Contains("\"MonthlyIncome\":4000", stored.InputsJson);
        Assert.Contains("\"WaitDays\":30", stored.InputsJson);
    }

    [Fact]
    public async Task Recalculate_RequiresReasonAndAppendsHistoryEvenWhenOutcomeIsUnchanged()
    {
        await AddActiveRuleSetAsync();
        var caseEntity = VerifiedCase();
        var service = CreateService(caseEntity);

        await service.CalculateAsync(caseEntity.Id);
        await service.RecalculateAsync(caseEntity.Id, "manager-1", "Manual review");

        Assert.Equal(2, _results.Items.Count);
        Assert.Equal(ScoreCalculationSource.Manual, _results.Items[1].CalculationSource);
        Assert.Equal("manager-1", _results.Items[1].CalculatedById);
        Assert.Equal("Manual review", _results.Items[1].RecalculationReason);
    }

    [Fact]
    public async Task Calculate_InvalidSurveyInputs_ReturnsRequiresReviewWithoutPriority()
    {
        await AddActiveRuleSetAsync();
        var caseEntity = VerifiedCase();
        caseEntity.Survey!.MonthlyIncome = -1m;

        var result = await CreateService(caseEntity).CalculateAsync(caseEntity.Id);

        Assert.NotNull(result);
        Assert.Equal(EligibilityRecommendation.RequiresReview, result.EligibilityRecommendation);
        Assert.Null(result.BaseScore);
        Assert.Null(result.PriorityScore);
    }

    [Fact]
    public async Task Calculate_UsesConfiguredPointTables()
    {
        const string pointTables = """
            {
              "financial": {
                "incomeWeight": 0,
                "housingWeight": 1,
                "housingPoints": {
                  "Owned": 0,
                  "Rented": 100,
                  "NoStableHousing": 100
                }
              }
            }
            """;
        await AddActiveRuleSetAsync(pointTables);
        var caseEntity = VerifiedCase();

        var result = await CreateService(caseEntity).CalculateAsync(caseEntity.Id);

        Assert.NotNull(result);
        Assert.Equal(100m, result.FinancialScore);
    }

    [Fact]
    public async Task Calculate_CaseNotFound_ReturnsNull()
    {
        await AddActiveRuleSetAsync();

        var result = await CreateService(null).CalculateAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task Calculate_NotVerifiedCase_IsRejected()
    {
        await AddActiveRuleSetAsync();
        var caseEntity = VerifiedCase();
        caseEntity.Status = CaseStatus.PendingReview;

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => CreateService(caseEntity).CalculateAsync(caseEntity.Id));
    }

    [Fact]
    public async Task Calculate_WithoutActiveRuleSet_IsRejected()
    {
        var caseEntity = VerifiedCase();

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => CreateService(caseEntity).CalculateAsync(caseEntity.Id));
    }

    [Fact]
    public async Task Calculate_MoreChildrenInSchoolThanSchoolAge_RequiresReview()
    {
        await AddActiveRuleSetAsync();
        var caseEntity = VerifiedCase(childrenInSchool: 5);

        var result = await CreateService(caseEntity).CalculateAsync(caseEntity.Id);

        Assert.NotNull(result);
        Assert.Equal(EligibilityRecommendation.RequiresReview, result.EligibilityRecommendation);
        Assert.Null(result.PriorityScore);
        Assert.Single(_results.Items);
    }

    [Fact]
    public async Task GetLatest_ReturnsNullWhenTheCaseWasNeverScored()
    {
        var result = await CreateService(null).GetLatestAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryScoreResults : IScoreResultRepository
    {
        public List<ScoreResult> Items { get; } = [];

        public Task<ScoreResult?> GetLatestByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items
                .Where(result => result.CaseId == caseId)
                .OrderByDescending(result => result.CalculatedAt)
                .FirstOrDefault());

        public Task AddAsync(ScoreResult result, CancellationToken cancellationToken = default)
        {
            Items.Add(result);
            return Task.CompletedTask;
        }
    }

    private sealed class StubCaseRepository(Case? caseEntity) : ICaseRepository
    {
        public Task<Case?> GetByIdAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default) =>
            Task.FromResult(caseEntity is not null && caseEntity.Id == id ? caseEntity : null);

        public Task<IReadOnlyList<Case>> GetByFamilyIdAsync(Guid familyId, bool includeDetails = true, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Case>> GetAllAsync(int page, int pageSize, bool includeDetails = true, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Case>> GetByStatusesAsync(IReadOnlyCollection<string> statuses, int page, int pageSize, bool includeDetails = true, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> HasOpenCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default, Guid? excludedCaseId = null) =>
            throw new NotSupportedException();

        public Task<Case?> GetOpenCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Case?> GetPausedCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AddAsync(Case caseEntity, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AddApprovalAsync(CaseApproval approval, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AddStatusHistoryAsync(CaseStatusHistory history, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}