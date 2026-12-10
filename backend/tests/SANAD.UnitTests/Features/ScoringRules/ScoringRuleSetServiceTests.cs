using SANAD.Application.Features.ScoringRules;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.ScoringRules;

public class ScoringRuleSetServiceTests
{
    private const string Actor = "user-1";

    private readonly FakeScoringRuleSetRepository _repository = new();
    private readonly ScoringRuleSetService _service;

    public ScoringRuleSetServiceTests()
    {
        _service = new ScoringRuleSetService(_repository, TimeProvider.System);
    }

    private static CreateScoringRuleSetRequest Request(
        decimal financial = 0.35m,
        decimal social = 0.25m,
        decimal health = 0.25m,
        decimal education = 0.15m,
        decimal threshold = 2000m,
        string pointTables = "{}") =>
        new()
        {
            WeightFinancial = financial,
            WeightSocial = social,
            WeightHealth = health,
            WeightEducation = education,
            PovertyThreshold = threshold,
            WaitLambda = 0.30m,
            WaitMaxDays = 60,
            PointTablesJson = pointTables
        };

    [Fact]
    public async Task Create_FirstRuleSet_IsVersionOneAndPendingApproval()
    {
        var dto = await _service.CreateAsync(Request(), Actor);

        Assert.Equal(1, dto.Version);
        Assert.False(dto.IsActive);
        Assert.Null(dto.ApprovedAt);
        Assert.Null(dto.ActivatedAt);
        Assert.Equal(Actor, dto.CreatedById);
        Assert.Equal(0.35m, dto.WeightFinancial);
        Assert.Equal(2000m, dto.PovertyThreshold);
    }

    [Fact]
    public async Task Create_SecondRuleSet_GetsNextVersionWithoutActivatingIt()
    {
        await _service.CreateAsync(Request(), Actor);
        var second = await _service.CreateAsync(Request(financial: 0.40m, social: 0.20m), Actor);

        Assert.Equal(2, second.Version);
        Assert.Equal(2, _repository.Items.Count);
        Assert.DoesNotContain(_repository.Items, item => item.IsActive);
        Assert.Null(await _service.GetActiveAsync());
    }

    private static ReviewScoringRuleSetRequest Review(string outcome = "Approved") =>
        new() { Outcome = outcome, Comments = "مراجعة معتمدة" };

    [Fact]
    public async Task AuditorApproval_ActivatesNewVersionAndReplacesPreviousVersion()
    {
        var current = await _service.CreateAsync(Request(), Actor);
        var currentActive = await _service.ReviewAsync(current.Id, Review(), "auditor-1");
        Assert.True(currentActive!.IsActive);

        var pending = await _service.CreateAsync(Request(financial: 0.40m, social: 0.20m), Actor);
        Assert.True((await _service.GetActiveAsync())!.IsActive);
        Assert.Equal(current.Id, (await _service.GetActiveAsync())!.Id);

        var nextActive = await _service.ReviewAsync(pending.Id, Review(), "auditor-2");

        Assert.NotNull(nextActive);
        Assert.True(nextActive!.IsActive);
        Assert.Equal("auditor-2", nextActive.ActivatedById);
        Assert.Null(nextActive.ApprovedAt);
        Assert.Equal(pending.Id, (await _service.GetActiveAsync())!.Id);
        Assert.False(_repository.Items.Single(item => item.Id == current.Id).IsActive);
        Assert.NotNull(_repository.Items.Single(item => item.Id == current.Id).ActivatedAt);
    }

    [Fact]
    public async Task AuditorRejection_LeavesCurrentActiveVersionUnchanged()
    {
        var current = await _service.CreateAsync(Request(), Actor);
        await _service.ReviewAsync(current.Id, Review(), "auditor-1");
        var pending = await _service.CreateAsync(Request(financial: 0.40m, social: 0.20m), Actor);
        var rejected = await _service.ReviewAsync(pending.Id, Review("Rejected"), "auditor-2");

        Assert.False(rejected!.IsActive);
        Assert.Null(rejected.ActivatedAt);
        Assert.Equal(current.Id, (await _service.GetActiveAsync())!.Id);
    }

    [Fact]
    public async Task ReconfirmingLegacyAuditorApproval_ActivatesPreviouslyApprovedVersion()
    {
        var created = await _service.CreateAsync(Request(), Actor);
        var legacy = _repository.Items.Single(item => item.Id == created.Id);
        legacy.ReviewedById = "auditor-1";
        legacy.ReviewedAt = DateTime.UtcNow.AddMinutes(-1);
        legacy.ReviewOutcome = "Approved";
        legacy.ReviewComments = "مراجعة سابقة";
        legacy.ApprovedById = "manager-1";
        legacy.ApprovedAt = DateTime.UtcNow;

        var activated = await _service.ReviewAsync(created.Id, Review(), "auditor-2");

        Assert.True(activated!.IsActive);
        Assert.Equal("auditor-2", activated.ReviewedById);
        Assert.Equal("auditor-2", activated.ActivatedById);
        Assert.Equal(activated.ReviewedAt, activated.ActivatedAt);
    }

    [Fact]
    public async Task AuditorCanRejectLegacyApprovedVersionWithoutChangingCurrentActiveVersion()
    {
        var current = await _service.CreateAsync(Request(), Actor);
        await _service.ReviewAsync(current.Id, Review(), "auditor-1");
        var created = await _service.CreateAsync(Request(financial: 0.40m, social: 0.20m), Actor);
        var legacy = _repository.Items.Single(item => item.Id == created.Id);
        legacy.ReviewedById = "legacy-auditor";
        legacy.ReviewedAt = DateTime.UtcNow.AddMinutes(-1);
        legacy.ReviewOutcome = "Approved";
        legacy.ReviewComments = "مراجعة سابقة";
        legacy.ApprovedById = "manager-1";
        legacy.ApprovedAt = DateTime.UtcNow;

        var rejected = await _service.ReviewAsync(created.Id, Review("Rejected"), "auditor-2");

        Assert.Equal("Rejected", rejected!.ReviewOutcome);
        Assert.Equal("auditor-2", rejected.ReviewedById);
        Assert.Equal("مراجعة معتمدة", rejected.ReviewComments);
        Assert.False(rejected.IsActive);
        Assert.Null(rejected.ActivatedAt);
        Assert.Equal(current.Id, (await _service.GetActiveAsync())!.Id);
    }

    [Fact]
    public async Task ManagerEditOfDraft_ClearsEarlierReview()
    {
        var created = await _service.CreateAsync(Request(), Actor);
        await _service.ReviewAsync(created.Id, Review("Rejected"), "auditor-1");

        var updated = await _service.UpdateDraftAsync(
            created.Id,
            new UpdateScoringRuleSetRequest
            {
                WeightFinancial = 0.40m,
                WeightSocial = 0.20m,
                WeightHealth = 0.25m,
                WeightEducation = 0.15m,
                PovertyThreshold = 2000m,
                WaitLambda = 0.30m,
                WaitMaxDays = 60,
                PointTablesJson = "{}"
            },
            Actor);

        Assert.NotNull(updated);
        Assert.Null(updated.ReviewedAt);
        Assert.Null(updated.ReviewOutcome);
        Assert.Equal(0.40m, updated.WeightFinancial);
        var reviewed = await _service.ReviewAsync(created.Id, Review(), "auditor-2");
        Assert.True(reviewed!.IsActive);
    }

    [Fact]
    public async Task Review_RequiresAnApprovedOrRejectedOutcomeAndComments()
    {
        var created = await _service.CreateAsync(Request(), Actor);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.ReviewAsync(created.Id, new ReviewScoringRuleSetRequest { Outcome = "Maybe", Comments = "x" }, "auditor-1"));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.ReviewAsync(created.Id, new ReviewScoringRuleSetRequest { Outcome = "Approved", Comments = " " }, "auditor-1"));
    }

    [Fact]
    public async Task Create_RejectsWeightsThatDoNotSumToOne()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _service.CreateAsync(Request(financial: 0.30m), Actor));

        Assert.Empty(_repository.Items);
    }

    [Fact]
    public async Task Create_RejectsWeightOutsideZeroToOneEvenWhenTheSumIsOne()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _service.CreateAsync(Request(financial: 1.2m, social: -0.2m, health: 0m, education: 0m), Actor));

        Assert.Empty(_repository.Items);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    public async Task Create_RejectsPointTablesThatAreNotAJsonObject(string pointTables)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _service.CreateAsync(Request(pointTables: pointTables), Actor));
    }

    [Fact]
    public async Task Create_RejectsMissingActor()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => _service.CreateAsync(Request(), " "));
    }

    [Fact]
    public async Task Create_RejectsNonPositivePovertyThreshold()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _service.CreateAsync(Request(threshold: 0m), Actor));
    }

    [Fact]
    public async Task GetActive_ReturnsNullWhenNoRuleSetExists()
    {
        var active = await _service.GetActiveAsync();

        Assert.Null(active);
    }
}