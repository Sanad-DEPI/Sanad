using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SANAD.Domain.Constants;

namespace SANAD.IntegrationTests;

public sealed class ScoringEndpointsTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private static string CalculateUrl(Guid caseId) => $"/api/scoring/cases/{caseId}/calculate";
    private static string LatestUrl(Guid caseId) => $"/api/scoring/cases/{caseId}/latest";

    private static HttpRequestMessage PostWithToken(string url, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(new { reason = "Manual verification" })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<string> TokenAsync(string role)
    {
        var (email, password) = await CreateUserAsync(role);
        return await LoginAsync(email, password);
    }

    [Fact]
    public async Task Calculate_WithoutToken_ReturnsUnauthorized()
    {
        var response = await Client.PostAsync(CalculateUrl(Guid.NewGuid()), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Latest_WithoutToken_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync(LatestUrl(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(AppRoles.SuperAdmin)]
    [InlineData(AppRoles.DocumentReviewer)]
    [InlineData(AppRoles.FieldOfficer)]
    [InlineData(AppRoles.Beneficiary)]
    [InlineData(AppRoles.Donor)]
    public async Task Calculate_AsNonManager_ReturnsForbidden(string role)
    {
        var token = await TokenAsync(role);

        var response = await Client.SendAsync(PostWithToken(CalculateUrl(Guid.NewGuid()), token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(AppRoles.DocumentReviewer)]
    [InlineData(AppRoles.FieldOfficer)]
    [InlineData(AppRoles.Beneficiary)]
    public async Task Latest_AsNonManager_ReturnsForbidden(string role)
    {
        var token = await TokenAsync(role);

        var response = await Client.SendAsync(GetWithToken(LatestUrl(Guid.NewGuid()), token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Calculate_UnknownCase_ReturnsNotFound()
    {
        var token = await TokenAsync(AppRoles.Manager);

        var response = await Client.SendAsync(PostWithToken(CalculateUrl(Guid.NewGuid()), token));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Latest_CaseNeverScored_ReturnsNotFound()
    {
        var token = await TokenAsync(AppRoles.Manager);

        var response = await Client.SendAsync(GetWithToken(LatestUrl(Guid.NewGuid()), token));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}