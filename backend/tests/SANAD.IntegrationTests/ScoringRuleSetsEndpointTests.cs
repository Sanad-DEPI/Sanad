using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SANAD.Application.Features.ScoringRules;
using SANAD.Domain.Constants;

namespace SANAD.IntegrationTests;

/// <summary>
/// Approved governance workflow: Manager draft -> Auditor review -> Manager approval -> Manager activation.
/// Activation must be impossible before both the review and the approval.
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
    public async Task Draft_RequiresAuditorReviewThenManagerApproval_BeforeActivation()
    {
        var managerToken = await TokenAsync(AppRoles.Manager);
        var auditorToken = await TokenAsync(AppRoles.Auditor);
        var draft = await CreateDraftAsync(managerToken);

        Assert.False(draft.IsActive);
        Assert.Null(draft.ReviewedAt);
        Assert.Null(draft.ApprovedAt);
        Assert.Null(draft.ActivatedAt);

        // Approval and activation are both refused before the Auditor review.
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/approve", managerToken, new { }))).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/activate", managerToken, new { confirmActivation = true }))).StatusCode);

        var reviewResponse = await Client.SendAsync(PostWithToken(
            $"{Url}/{draft.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Approved, comments = "تم التحقق من الأوزان وجداول النقاط." }));
        var reviewed = await ReadApiAsync<ScoringRuleSetDto>(reviewResponse);

        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
        Assert.NotNull(reviewed.Data);
        Assert.Equal(ScoringReviewOutcome.Approved, reviewed.Data!.ReviewOutcome);
        Assert.NotNull(reviewed.Data.ReviewedAt);
        Assert.False(string.IsNullOrWhiteSpace(reviewed.Data.ReviewedById));
        Assert.Equal("تم التحقق من الأوزان وجداول النقاط.", reviewed.Data.ReviewComments);

        // Reviewed but not yet approved: activation is still refused.
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/activate", managerToken, new { confirmActivation = true }))).StatusCode);

        var approveResponse = await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/approve", managerToken, new { }));
        var approved = await ReadApiAsync<ScoringRuleSetDto>(approveResponse);
        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);
        Assert.NotNull(approved.Data!.ApprovedAt);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/activate", managerToken, new { confirmActivation = false }))).StatusCode);

        var activateResponse = await Client.SendAsync(
            PostWithToken($"{Url}/{draft.Id}/activate", managerToken, new { confirmActivation = true }));
        var activated = await ReadApiAsync<ScoringRuleSetDto>(activateResponse);

        Assert.Equal(HttpStatusCode.OK, activateResponse.StatusCode);
        Assert.True(activated.Data!.IsActive);
        Assert.NotNull(activated.Data.ActivatedAt);

        var activeResponse = await Client.SendAsync(GetWithToken($"{Url}/active", managerToken));
        var active = await ReadApiAsync<ScoringRuleSetDto>(activeResponse);
        Assert.Equal(draft.Id, active.Data!.Id);
    }

    [Fact]
    public async Task AuditorRejection_PreventsApprovalAndActivation()
    {
        var managerToken = await TokenAsync(AppRoles.Manager);
        var auditorToken = await TokenAsync(AppRoles.Auditor);
        var draft = await CreateDraftAsync(managerToken);

        var reviewResponse = await Client.SendAsync(PostWithToken(
            $"{Url}/{draft.Id}/review",
            auditorToken,
            new { outcome = ScoringReviewOutcome.Rejected, comments = "جداول النقاط غير مكتملة." }));
        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/approve", managerToken, new { }))).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/activate", managerToken, new { confirmActivation = true }))).StatusCode);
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
            new { outcome = ScoringReviewOutcome.Approved, comments = "مراجعة أولية" }));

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

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/approve", managerToken, new { }))).StatusCode);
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
            await Client.SendAsync(PostWithToken(
                $"{Url}/{draft.Id}/review",
                auditorToken,
                new { outcome = ScoringReviewOutcome.Approved, comments = "مراجعة معتمدة" }));
            await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/approve", managerToken, new { }));
            Assert.Equal(
                HttpStatusCode.OK,
                (await Client.SendAsync(PostWithToken($"{Url}/{draft.Id}/activate", managerToken, new { confirmActivation = true }))).StatusCode);
        }

        var active = await ReadApiAsync<ScoringRuleSetDto>(
            await Client.SendAsync(GetWithToken($"{Url}/active", managerToken)));
        Assert.Equal(second.Id, active.Data!.Id);

        var list = await ReadApiAsync<List<ScoringRuleSetDto>>(
            await Client.SendAsync(GetWithToken(Url, managerToken)));
        Assert.Single(list.Data!.Where(item => item.IsActive));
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
