using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Common;
using SANAD.Application.Features.Auth;
using SANAD.Application.Features.StaffAdministration;
using SANAD.Domain.Constants;
using SANAD.Infrastructure.Identity;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public sealed class StaffAdministrationEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task StaffEndpoints_RequireSuperAdmin()
    {
        var unauthenticated = await Client.GetAsync("/api/admin/staff");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);

        var (email, password) = await CreateUserAsync(AppRoles.Manager);
        var token = await LoginAsync(email, password);
        var forbidden = await Client.SendAsync(GetWithToken("/api/admin/staff", token));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task GetAll_ReturnsOnlyStaffAccounts()
    {
        var token = await SuperAdminTokenAsync();
        await CreateUserAsync(AppRoles.Donor);
        var staff = await CreateStaffAsync(token, AppRoles.FieldOfficer);

        var response = await Client.SendAsync(GetWithToken("/api/admin/staff", token));
        var body = await ReadApiAsync<IReadOnlyList<StaffAccountDto>>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.Succeeded);
        Assert.Contains(body.Data!, account => account.Id == staff.Id);
        Assert.DoesNotContain(body.Data!, account => account.Role == AppRoles.SuperAdmin);
        Assert.DoesNotContain(body.Data!, account => account.Role == AppRoles.Donor);
    }

    [Fact]
    public async Task Create_ReturnsAccountWithoutPasswordAndAssignsExactlyOneStaffRole()
    {
        var token = await SuperAdminTokenAsync();
        var email = $"staff-{Guid.NewGuid():N}@example.test";
        const string password = "Staff@12345";
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/staff")
        {
            Content = JsonContent.Create(new { email, password, role = AppRoles.Manager })
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);
        var responseText = await response.Content.ReadAsStringAsync();
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<StaffAccountDto>>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(body?.Data);
        Assert.Equal(email, body.Data.Email);
        Assert.Equal(AppRoles.Manager, body.Data.Role);
        Assert.True(body.Data.IsActive);
        Assert.DoesNotContain(password, responseText, StringComparison.Ordinal);

        using var scope = Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.Equal(new[] { AppRoles.Manager }, await users.GetRolesAsync(user));
        Assert.True(await users.CheckPasswordAsync(user, password));
    }

    [Theory]
    [InlineData(AppRoles.SuperAdmin)]
    [InlineData(AppRoles.Donor)]
    [InlineData(AppRoles.Beneficiary)]
    [InlineData("GuestDonor")]
    public async Task Create_RejectsNonStaffRoles(string role)
    {
        var token = await SuperAdminTokenAsync();
        var email = $"invalid-staff-{Guid.NewGuid():N}@example.test";

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/staff")
        {
            Content = JsonContent.Create(new { email, password = "Staff@12345", role })
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = Factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
            .FindByEmailAsync(email);
        Assert.Null(user);
    }

    [Fact]
    public async Task Create_RejectsDuplicateEmail()
    {
        var token = await SuperAdminTokenAsync();
        var (email, _) = await CreateUserAsync(AppRoles.Donor);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/staff")
        {
            Content = JsonContent.Create(new { email, password = "Staff@12345", role = AppRoles.Manager })
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task ChangeRole_ChangesOnlyStaffRoleAndRejectsPublicAccountConversion()
    {
        var token = await SuperAdminTokenAsync();
        var staff = await CreateStaffAsync(token, AppRoles.FieldOfficer);

        using var authorizedRequest = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/admin/staff/{staff.Id}/role")
        {
            Content = JsonContent.Create(new { role = AppRoles.Manager })
        };
        authorizedRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var changeRole = await Client.SendAsync(authorizedRequest);
        var changeBody = await ReadApiAsync<StaffAccountDto>(changeRole);

        Assert.Equal(HttpStatusCode.OK, changeRole.StatusCode);
        Assert.Equal(AppRoles.Manager, changeBody.Data?.Role);

        var (publicEmail, _) = await CreateUserAsync(AppRoles.Donor);
        using var scope = Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var publicUser = await users.FindByEmailAsync(publicEmail);
        Assert.NotNull(publicUser);

        using var publicChange = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/admin/staff/{publicUser.Id}/role")
        {
            Content = JsonContent.Create(new { role = AppRoles.Manager })
        };
        publicChange.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var publicResponse = await Client.SendAsync(publicChange);

        Assert.Equal(HttpStatusCode.Conflict, publicResponse.StatusCode);
        Assert.Equal(new[] { AppRoles.Donor }, await users.GetRolesAsync(publicUser));
    }

    [Fact]
    public async Task Deactivation_BlocksLoginAndRefreshButLeavesIssuedAccessTokenValidUntilExpiry()
    {
        var adminToken = await SuperAdminTokenAsync();
        var staff = await CreateStaffAsync(adminToken, AppRoles.Manager);
        var loginResponse = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = staff.Email, password = "Staff@12345" });
        var login = await ReadApiAsync<LoginResponse>(loginResponse);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        Assert.NotNull(login.Data);

        using var deactivateRequest = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/admin/staff/{staff.Id}/activation")
        {
            Content = JsonContent.Create(new { isActive = false })
        };
        deactivateRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
        var deactivated = await Client.SendAsync(deactivateRequest);
        var deactivatedBody = await ReadApiAsync<StaffAccountDto>(deactivated);
        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.False(deactivatedBody.Data?.IsActive);

        var deniedLogin = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = staff.Email, password = "Staff@12345" });
        Assert.Equal(HttpStatusCode.Unauthorized, deniedLogin.StatusCode);

        var deniedRefresh = await Client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = login.Data.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, deniedRefresh.StatusCode);

        var existingAccess = await Client.SendAsync(
            GetWithToken("/api/test/authenticated", login.Data.Token));
        Assert.Equal(HttpStatusCode.OK, existingAccess.StatusCode);

        using var reactivateRequest = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/admin/staff/{staff.Id}/activation")
        {
            Content = JsonContent.Create(new { isActive = true })
        };
        reactivateRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
        var reactivated = await Client.SendAsync(reactivateRequest);
        var reactivatedBody = await ReadApiAsync<StaffAccountDto>(reactivated);
        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
        Assert.True(reactivatedBody.Data?.IsActive);

        var restoredLogin = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = staff.Email, password = "Staff@12345" });
        Assert.Equal(HttpStatusCode.OK, restoredLogin.StatusCode);
    }

    [Fact]
    public async Task Mutations_AreAvailableOutsideDevelopmentAndRecordAuditLog()
    {
        using var productionFactory = new SanadWebApplicationFactory("Production");
        using var client = productionFactory.CreateClient();
        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "initial-superadmin@example.test", password = "Test@12345" });
        var login = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        Assert.NotNull(login?.Data);

        var staffEmail = $"production-staff-{Guid.NewGuid():N}@example.test";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/staff")
        {
            Content = JsonContent.Create(new
            {
                email = staffEmail,
                password = "Staff@12345",
                role = AppRoles.Manager
            })
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer",
            login.Data.Token);

        var response = await client.SendAsync(request);
        var createdBody = await response.Content.ReadFromJsonAsync<ApiResponse<StaffAccountDto>>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(createdBody?.Data);

        using var scope = productionFactory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var auditEntry = await db.Set<SANAD.Domain.Entities.AuditLog>()
            .FirstOrDefaultAsync(x => x.EntityId == createdBody.Data.Id);
        Assert.NotNull(auditEntry);
    }

    private async Task<string> SuperAdminTokenAsync()
    {
        var (email, password) = await CreateUserAsync(AppRoles.SuperAdmin);
        return await LoginAsync(email, password);
    }

    private async Task<StaffAccountDto> CreateStaffAsync(string token, string role)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/staff")
        {
            Content = JsonContent.Create(new
            {
                email = $"staff-{Guid.NewGuid():N}@example.test",
                password = "Staff@12345",
                role
            })
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await Client.SendAsync(request);
        var body = await ReadApiAsync<StaffAccountDto>(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(body.Data);
        return body.Data;
    }
}

