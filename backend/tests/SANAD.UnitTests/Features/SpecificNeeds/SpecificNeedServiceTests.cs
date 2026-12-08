using SANAD.Application.Features.SpecificNeeds;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.SpecificNeeds;

public class SpecificNeedServiceTests
{
    private static readonly string[] Officer = [AppRoles.FieldOfficer];
    private static readonly string[] Reviewer = [AppRoles.DocumentReviewer];
    private static readonly string[] Beneficiary = [AppRoles.Beneficiary];

    private sealed class FakeNeedRepository : ISpecificNeedRepository
    {
        public List<SpecificNeed> Items { get; } = [];

        public Task<SpecificNeed?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(n => n.Id == id));

        public Task<IReadOnlyList<SpecificNeed>> ListByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SpecificNeed>>(Items.Where(n => n.CaseId == caseId).ToList());

        public Task AddAsync(SpecificNeed need, CancellationToken cancellationToken = default)
        {
            Items.Add(need);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(SpecificNeed need, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private readonly FakeCaseService _cases = new() { Status = "PendingReview" };
    private readonly FakeNeedRepository _needs = new();
    private readonly SpecificNeedService _service;
    private readonly Guid _caseId = Guid.NewGuid();

    public SpecificNeedServiceTests()
    {
        _service = new SpecificNeedService(_cases, _needs, TimeProvider.System);
    }

    private static CreateSpecificNeedRequest Request(decimal price = 500m) =>
        new() { Description = "Wheelchair", Category = "Health", EstimatedPrice = price };

    [Fact]
    public async Task Create_ByFieldOfficer_SavesOpenNeedWithZeroFunding()
    {
        var result = await _service.CreateAsync(_caseId, "fo1", Officer, Request());

        Assert.True(result.Succeeded);
        Assert.Equal(NeedStatus.Open, result.Data!.Status);
        Assert.Equal(0m, result.Data.FundedAmount);
        Assert.Single(_needs.Items);
    }

    [Fact]
    public async Task Create_ByNonOfficer_IsRejected()
    {
        var result = await _service.CreateAsync(_caseId, "u1", Reviewer, Request());

        Assert.False(result.Succeeded);
        Assert.Empty(_needs.Items);
    }

    [Fact]
    public async Task Create_CaseNotPendingReview_IsRejected()
    {
        _cases.Status = "Draft";

        var result = await _service.CreateAsync(_caseId, "fo1", Officer, Request());

        Assert.False(result.Succeeded);
        Assert.Empty(_needs.Items);
    }

    [Fact]
    public async Task Create_NoAccessToCase_IsRejected()
    {
        _cases.Allowed = false;

        var result = await _service.CreateAsync(_caseId, "fo1", Officer, Request());

        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Create_NonPositivePrice_IsRejected(int price)
    {
        var result = await _service.CreateAsync(_caseId, "fo1", Officer, Request(price));

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task List_ByBeneficiary_IsRejected()
    {
        var result = await _service.ListAsync(_caseId, "u1", Beneficiary);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task List_ByReviewer_IsDenied()
    {
        await _service.CreateAsync(_caseId, "fo1", Officer, Request());

        // FR-ROLE-8: the reviewer must not receive needs-assessment or financial details.
        var result = await _service.ListAsync(_caseId, "rev1", Reviewer);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task ReviewList_ByReviewer_ReturnsTheNeedWithoutFinancialFields()
    {
        await _service.CreateAsync(_caseId, "fo1", Officer, Request());

        var result = await _service.ListForReviewAsync(_caseId, "rev1", Reviewer);

        Assert.True(result.Succeeded);
        var need = Assert.Single(result.Data!);
        Assert.Equal("Wheelchair", need.Description);
        Assert.Equal(_caseId, need.CaseId);
    }

    [Fact]
    public async Task ReviewList_ByFieldOfficer_IsDenied()
    {
        var result = await _service.ListForReviewAsync(_caseId, "fo1", Officer);

        Assert.False(result.Succeeded);
    }

    private async Task<Guid> SeedNeedAsync()
    {
        var created = await _service.CreateAsync(_caseId, "fo1", Officer, Request());
        return created.Data!.Id;
    }

    [Fact]
    public async Task PartialAssistance_ByReviewer_StoresDecisionAndReason()
    {
        var id = await SeedNeedAsync();

        var result = await _service.RecordPartialAssistanceAsync(
            id, "rev1", Reviewer, new PartialAssistanceRequest { Suitable = true, Reason = " can be split " });

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.PartialAssistanceSuitable);
        Assert.Equal("can be split", result.Data.PartialAssistanceReason);
    }

    [Fact]
    public async Task PartialAssistance_WithoutReason_IsRejected()
    {
        var id = await SeedNeedAsync();

        var result = await _service.RecordPartialAssistanceAsync(
            id, "rev1", Reviewer, new PartialAssistanceRequest { Suitable = false, Reason = " " });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task PartialAssistance_ByFieldOfficer_IsRejected()
    {
        var id = await SeedNeedAsync();

        var result = await _service.RecordPartialAssistanceAsync(
            id, "fo1", Officer, new PartialAssistanceRequest { Suitable = true, Reason = "x" });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task PartialAssistance_CaseNotPendingReview_IsRejected()
    {
        var id = await SeedNeedAsync();
        _cases.Status = "Verified";

        var result = await _service.RecordPartialAssistanceAsync(
            id, "rev1", Reviewer, new PartialAssistanceRequest { Suitable = true, Reason = "x" });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task PartialAssistance_UnknownNeed_Fails()
    {
        var result = await _service.RecordPartialAssistanceAsync(
            Guid.NewGuid(), "rev1", Reviewer, new PartialAssistanceRequest { Suitable = true, Reason = "x" });

        Assert.False(result.Succeeded);
    }
}