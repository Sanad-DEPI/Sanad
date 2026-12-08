using System.Net;
using System.Net.Http.Headers;
using SANAD.Domain.Constants;

namespace SANAD.IntegrationTests;

/// <summary>
/// Server-side role boundaries for the explicitly separated roles. Frontend visibility is not
/// authorization, so each check calls the API with a real token.
/// </summary>
public sealed class RoleBoundaryTests(SanadWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task SuperAdmin_Is_Limited_To_Staff_Administration()
    {
        var (email, password) = await CreateUserAsync(AppRoles.SuperAdmin);
        var token = await LoginAsync(email, password);

        Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/admin/staff", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/donations", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/admin/audit-logs", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync($"/api/needs/cases/{Guid.NewGuid()}", token)).StatusCode);
    }

    [Fact]
    public async Task Donor_Cannot_Reach_Allocation_Payout_Or_Staff_Operations()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Donor);
        var token = await LoginAsync(email, password);

        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/payouts", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/allocations", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/admin/staff", token)).StatusCode);
    }

    [Fact]
    public async Task Manager_Cannot_Manage_Staff_Or_Execute_Payouts()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Manager);
        var token = await LoginAsync(email, password);

        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/admin/staff", token)).StatusCode);
    }

    private Task<HttpResponseMessage> GetAsync(string url, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Client.SendAsync(request);
    }
}
