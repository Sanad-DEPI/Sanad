using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Common;
using SANAD.Application.Features.Auth;
using SANAD.Domain.Constants;
using SANAD.Infrastructure.Identity;

namespace SANAD.IntegrationTests;

public sealed class DevPaymentsProductionTests
{
    private const string Password = "Test@12345";

    [Fact]
    public async Task Simulate_InProduction_IsNotAvailableToDonors()
    {
        using var factory = new SanadWebApplicationFactory("Production");
        var client = factory.CreateClient();
        var email = $"donor-{Guid.NewGuid():N}@example.test";

        using (var scope = factory.Services.CreateScope())
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            if (!await roles.RoleExistsAsync(AppRoles.Donor))
            {
                Assert.True((await roles.CreateAsync(new IdentityRole(AppRoles.Donor))).Succeeded);
            }

            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            Assert.True((await users.CreateAsync(user, Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, AppRoles.Donor)).Succeeded);
        }

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        var loginBody = await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        Assert.NotNull(loginBody?.Data);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/dev/payments/simulate")
        {
            Content = JsonContent.Create(new { gatewayRef = "fake-1", succeeded = true })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginBody.Data.Token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
