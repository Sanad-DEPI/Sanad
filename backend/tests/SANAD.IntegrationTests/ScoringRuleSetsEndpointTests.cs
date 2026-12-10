using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.ScoringRules;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

/// <summary>
/// Approved workflow: Manager draft -> Auditor review; approval activates the new version immediately.
/// </summary>
public sealed class ScoringRuleSetsEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string Url = "/api/scoring/rule-sets";

    private static object ValidBody(decimal financial = 0.35m, decimal social = 0.25m) => new
    {
        weightFinancial = financial,
        weightSocial = social,
        weightHealth = 0.25m,
        weightEducation = 0.15m,
        povertyThreshold = 2000m,
        waitLambda = 0.30m,
        waitMaxDays = 60,
        baseScoreThreshold = 50m,
        pointTablesJson = "{}"
    };

    private static HttpRequestMessage PostWithToken(string url, string token, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<string> TokenAsync(string role)
    {
        var (email, password) = await CreateUserAsync(role);
        return await LoginAsync(email, password);
    }

    private async Task<ScoringRuleSetDto> CreateDraftAsync(string managerToken)
    {
        var response = await Client.SendAsync(PostWithToken(Url, managerToken, ValidBody()));
        var body = await ReadApiAsync<ScoringRuleSetDto>(response);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(body.Data);
        return body.Data!;
    }

    [Fact]
    public async Task AuditorApproval_ActivatesNewVersionAndLeavesCurrentVersionActiveUntilThen()
    {
        var managerToken = await TokenAsync(AppRoles.Manager);
        var auditorToken = await TokenAsync(AppRoles.Auditor);
        var first = await CreateDraftAsync(managerToken);
        var firstReview = await Client.SendAsync(PostWithToken(
            $"{Url}/{first.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Approved, comments = "مراجعة معتمدة" }));
        Assert.Equal(HttpStatusCode.OK, firstReview.StatusCode);

        var second = await CreateDraftAsync(managerToken);
        var activeBeforeReview = await ReadApiAsync<ScoringRuleSetDto>(
            await Client.SendAsync(GetWithToken($"{Url}/active", managerToken)));
        Assert.Equal(first.Id, activeBeforeReview.Data!.Id);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await Client.SendAsync(PostWithToken($"{Url}/{second.Id}/approve", managerToken, new { }))).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await Client.SendAsync(PostWithToken($"{Url}/{second.Id}/activate", managerToken, new { confirmActivation = true }))).StatusCode);

        var reviewResponse = await Client.SendAsync(PostWithToken(
            $"{Url}/{second.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Approved, comments = "تم التحقق من الأوزان وجداول النقاط." }));
        var activated = await ReadApiAsync<ScoringRuleSetDto>(reviewResponse);

        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
        Assert.NotNull(activated.Data);
        Assert.Equal(ScoringReviewOutcome.Approved, activated.Data!.ReviewOutcome);
        Assert.NotNull(activated.Data.ReviewedAt);
        Assert.False(string.IsNullOrWhiteSpace(activated.Data.ReviewedById));
        Assert.Equal("تم التحقق من الأوزان وجداول النقاط.", activated.Data.ReviewComments);
        Assert.True(activated.Data.IsActive);
        Assert.Equal(activated.Data.ReviewedById, activated.Data.ActivatedById);
        Assert.Equal(activated.Data.ReviewedAt, activated.Data.ActivatedAt);
        Assert.Null(activated.Data.ApprovedAt);

        var activeResponse = await Client.SendAsync(GetWithToken($"{Url}/active", managerToken));
        var active = await ReadApiAsync<ScoringRuleSetDto>(activeResponse);
        Assert.Equal(second.Id, active.Data!.Id);
        var list = await ReadApiAsync<List<ScoringRuleSetDto>>(
            await Client.SendAsync(GetWithToken(Url, managerToken)));
        Assert.NotNull(list.Data);
        Assert.False(list.Data!.Single(item => item.Id == first.Id).IsActive);
        Assert.NotNull(list.Data.Single(item => item.Id == first.Id).ActivatedAt);
    }

    [Fact]
    public async Task AuditorRejection_LeavesCurrentActiveVersionUnchanged()
    {
        var managerToken = await TokenAsync(AppRoles.Manager);
        var auditorToken = await TokenAsync(AppRoles.Auditor);
        var current = await CreateDraftAsync(managerToken);
        await Client.SendAsync(PostWithToken(
            $"{Url}/{current.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Approved, comments = "مراجعة معتمدة" }));
        var draft = await CreateDraftAsync(managerToken);

        var reviewResponse = await Client.SendAsync(PostWithToken(
            $"{Url}/{draft.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Rejected, comments = "جداول النقاط غير مكتملة." }));
        var rejected = await ReadApiAsync<ScoringRuleSetDto>(reviewResponse);
        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
        Assert.Equal(ScoringReviewOutcome.Rejected, rejected.Data!.ReviewOutcome);
        Assert.False(rejected.Data.IsActive);
        Assert.Null(rejected.Data.ActivatedAt);

        var active = await ReadApiAsync<ScoringRuleSetDto>(
            await Client.SendAsync(GetWithToken($"{Url}/active", managerToken)));
        Assert.Equal(current.Id, active.Data!.Id);
    }

    [Fact]
    public async Task AuditorCanRejectLegacyApprovedVersionThatWasNeverActivated()
    {
        var managerToken = await TokenAsync(AppRoles.Manager);
        var auditorToken = await TokenAsync(AppRoles.Auditor);
        var current = await CreateDraftAsync(managerToken);
        await Client.SendAsync(PostWithToken(
            $"{Url}/{current.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Approved, comments = "مراجعة معتمدة" }));
        var legacy = await CreateDraftAsync(managerToken);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var entity = await db.Set<ScoringRuleSet>().SingleAsync(item => item.Id == legacy.Id);
            entity.ReviewedById = "legacy-auditor";
            entity.ReviewedAt = DateTime.UtcNow.AddMinutes(-1);
            entity.ReviewOutcome = ScoringReviewOutcome.Approved;
            entity.ReviewComments = "موافقة قديمة";
            entity.ApprovedById = "legacy-manager";
            entity.ApprovedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        var response = await Client.SendAsync(PostWithToken(
            $"{Url}/{legacy.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Rejected, comments = "يجب تعديل جداول النقاط." }));
        var rejected = await ReadApiAsync<ScoringRuleSetDto>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ScoringReviewOutcome.Rejected, rejected.Data!.ReviewOutcome);
        Assert.Equal("يجب تعديل جداول النقاط.", rejected.Data.ReviewComments);
        Assert.False(rejected.Data.IsActive);
        Assert.Null(rejected.Data.ActivatedAt);

        var active = await ReadApiAsync<ScoringRuleSetDto>(
            await Client.SendAsync(GetWithToken($"{Url}/active", managerToken)));
        Assert.Equal(current.Id, active.Data!.Id);
    }

    [Fact]
    public async Task OnlyAuditorMayReview_AndReviewInputIsValidated()
    {
        var managerToken = await TokenAsync(AppRoles.Manager);
        var auditorToken = await TokenAsync(AppRoles.Auditor);
        var draft = await CreateDraftAsync(managerToken);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await Client.SendAsync(PostWithToken(
                $"{Url}/{draft.Id}/review",
                managerToken,
                new { outcome = ScoringReviewOutcome.Approved, comments = "self review" }))).StatusCode);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken(
                $"{Url}/{draft.Id}/review",
                auditorToken,
                new { outcome = "Maybe", comments = "غير محدد" }))).StatusCode);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken(
                $"{Url}/{draft.Id}/review",
                auditorToken,
                new { outcome = ScoringReviewOutcome.Approved, comments = "   " }))).StatusCode);
    }

    [Fact]
    public async Task ManagerEditOfDraft_ClearsEarlierReview()
    {
        var managerToken = await TokenAsync(AppRoles.Manager);
        var auditorToken = await TokenAsync(AppRoles.Auditor);
        var draft = await CreateDraftAsync(managerToken);

        await Client.SendAsync(PostWithToken(
            $"{Url}/{draft.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Rejected, comments = "يجب تعديل جداول النقاط." }));

        using var update = new HttpRequestMessage(HttpMethod.Put, $"{Url}/{draft.Id}")
        {
            Content = JsonContent.Create(ValidBody(financial: 0.40m, social: 0.20m))
        };
        update.Headers.Authorization = new AuthenticationHeaderValue("Bearer", managerToken);

        var updateResponse = await Client.SendAsync(update);
        var updated = await ReadApiAsync<ScoringRuleSetDto>(updateResponse);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        Assert.Null(updated.Data!.ReviewedAt);
        Assert.Null(updated.Data.ReviewOutcome);
        Assert.Equal(0.40m, updated.Data.WeightFinancial);

        var reviewAfterEdit = await Client.SendAsync(PostWithToken(
            $"{Url}/{draft.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Approved, comments = "تمت المراجعة بعد التعديل." }));
        Assert.Equal(HttpStatusCode.OK, reviewAfterEdit.StatusCode);
    }

    [Fact]
    public async Task OnlyOneRuleSetIsActiveAtATime()
    {
        var managerToken = await TokenAsync(AppRoles.Manager);
        var auditorToken = await TokenAsync(AppRoles.Auditor);
        var first = await CreateDraftAsync(managerToken);
        var second = await CreateDraftAsync(managerToken);

        foreach (var draft in new[] { first, second })
        {
            var response = await Client.SendAsync(PostWithToken(
                $"{Url}/{draft.Id}/review",
                auditorToken,
                new { outcome = ScoringReviewOutcome.Approved, comments = "مراجعة معتمدة" }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var active = await ReadApiAsync<ScoringRuleSetDto>(
            await Client.SendAsync(GetWithToken($"{Url}/active", managerToken)));
        Assert.Equal(second.Id, active.Data!.Id);

        var list = await ReadApiAsync<List<ScoringRuleSetDto>>(
            await Client.SendAsync(GetWithToken(Url, managerToken)));
        Assert.Single(list.Data!, item => item.IsActive);
    }

    [Fact]
    public async Task Create_WithWeightsNotSummingToOne_ReturnsBadRequest()
    {
        var token = await TokenAsync(AppRoles.Manager);

        var response = await Client.SendAsync(PostWithToken(Url, token, ValidBody(financial: 0.30m)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsSuperAdmin_ReturnsForbidden()
    {
        var token = await TokenAsync(AppRoles.SuperAdmin);

        var response = await Client.SendAsync(PostWithToken(Url, token, ValidBody()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsAuditor_ReturnsForbidden()
    {
        var token = await TokenAsync(AppRoles.Auditor);

        var response = await Client.SendAsync(PostWithToken(Url, token, ValidBody()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutToken_ReturnsUnauthorized()
    {
        var response = await Client.PostAsJsonAsync(Url, ValidBody());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_AsManager_ShowsAllCreatedVersions()
    {
        var token = await TokenAsync(AppRoles.Manager);
        await Client.SendAsync(PostWithToken(Url, token, ValidBody()));
        await Client.SendAsync(PostWithToken(Url, token, ValidBody(financial: 0.40m, social: 0.20m)));

        var response = await Client.SendAsync(GetWithToken(Url, token));
        var body = await ReadApiAsync<List<ScoringRuleSetDto>>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        Assert.True(body.Data.Count >= 2);
        Assert.Equal(body.Data.Max(ruleSet => ruleSet.Version), body.Data[0].Version);
    }

    [Fact]
    public async Task List_AsFieldOfficer_ReturnsForbidden()
    {
        var token = await TokenAsync(AppRoles.FieldOfficer);

        var response = await Client.SendAsync(GetWithToken(Url, token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
