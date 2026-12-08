using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Common;
using SANAD.Application.Features.Families;
using SANAD.Domain.Constants;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public sealed class FamiliesEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Beneficiary_OnboardingCompletesAtomicallyAndUnlocksFeatures()
    {
        var email = $"onboarding-{Guid.NewGuid():N}@example.test";
        var registration = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = TestPassword,
            accountType = AppRoles.Beneficiary
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        var token = await LoginAsync(email, TestPassword);
        using (var pendingFamilyRequest = GetWithToken("/api/families/me", token))
        {
            var pendingFamilyResponse = await Client.SendAsync(pendingFamilyRequest);
            Assert.Equal(HttpStatusCode.Forbidden, pendingFamilyResponse.StatusCode);
        }

        using (var pendingCasesRequest = GetWithToken("/api/cases/me", token))
        {
            var pendingCasesResponse = await Client.SendAsync(pendingCasesRequest);
            Assert.Equal(HttpStatusCode.Forbidden, pendingCasesResponse.StatusCode);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/families")
        {
            Content = JsonContent.Create(new
            {
                headFullName = "مريم علي",
                address = "القاهرة",
                phone = "+201234567890",
                governorate = "القاهرة",
                members = new object[]
                {
                    new
                    {
                        fullName = "مريم علي",
                        nationalId = NewNationalId(),
                        birthDate = "1990-01-01",
                        gender = "أنثى",
                        relation = "رب الأسرة",
                        isProvider = true,
                        isHouseholdHead = true
                    },
                    new
                    {
                        fullName = "علي مريم",
                        nationalId = (string?)null,
                        birthDate = "2014-01-01",
                        gender = "ذكر",
                        relation = "ابن",
                        isProvider = false,
                        isHouseholdHead = false
                    },
                    new
                    {
                        fullName = "سارة مريم",
                        nationalId = (string?)null,
                        birthDate = "2016-01-01",
                        gender = "أنثى",
                        relation = "ابنة",
                        isProvider = false,
                        isHouseholdHead = false
                    }
                }
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var onboardingResponse = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, onboardingResponse.StatusCode);
        var familyResponse = await ReadApiAsync<FamilyDto>(onboardingResponse);
        Assert.NotNull(familyResponse.Data);
        Assert.Equal(3, familyResponse.Data.Members.Count);
        Assert.All(familyResponse.Data.Members.Skip(1), member => Assert.Null(member.NationalId));

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(item => item.Email == email);
            Assert.True(user.IsOnboardingComplete);
            Assert.True(await db.Families.AnyAsync(item => item.PrimaryBeneficiaryUserId == user.Id));
        }

        using var completedFamilyRequest = GetWithToken("/api/families/me", token);
        var completedFamilyResponse = await Client.SendAsync(completedFamilyRequest);
        Assert.Equal(HttpStatusCode.OK, completedFamilyResponse.StatusCode);

        using var completedCasesRequest = GetWithToken("/api/cases/me", token);
        var completedCasesResponse = await Client.SendAsync(completedCasesRequest);
        Assert.Equal(HttpStatusCode.OK, completedCasesResponse.StatusCode);
    }

    [Fact]
    public async Task Beneficiary_OnboardingWithoutMembersDoesNotCompleteAccount()
    {
        var email = $"onboarding-empty-{Guid.NewGuid():N}@example.test";
        await Client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = TestPassword,
            accountType = AppRoles.Beneficiary
        });

        var token = await LoginAsync(email, TestPassword);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/families")
        {
            Content = JsonContent.Create(new
            {
                headFullName = "مريم علي",
                address = "القاهرة",
                phone = "+201234567890",
                governorate = "القاهرة",
                members = Array.Empty<object>()
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(item => item.Email == email);
        Assert.False(user.IsOnboardingComplete);
        Assert.False(await db.Families.AnyAsync(item => item.PrimaryBeneficiaryUserId == user.Id));
    }

    [Fact]
    public async Task Manager_GetFamilyById_ReturnsIdentityProfileWithoutInternalFields()
    {
        var family = await CreateFamilyAsync();
        var token = await CreateManagerTokenAsync();

        var response = await Client.SendAsync(GetWithToken($"/api/families/{family.Id}", token));
        var json = await response.Content.ReadAsStringAsync();
        var body = await ReadApiAsync<FamilyDto>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.Succeeded);
        Assert.NotNull(body.Data);
        Assert.Equal("أحمد علي", body.Data.HeadFullName);
        Assert.Equal("القاهرة", body.Data.Governorate);
        Assert.Single(body.Data.Members);
        Assert.Equal(family.NationalId, body.Data.Members[0].NationalId);

        Assert.Contains("\"headFullName\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"address\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"phone\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"nationalId\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"birthDate\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"nationalIdHash\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"primaryBeneficiaryUserId\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Manager_GetFamilies_ReturnsSummariesWithoutInternalIdentifiers()
    {
        await CreateFamilyAsync();
        var token = await CreateManagerTokenAsync();

        var response = await Client.SendAsync(GetWithToken("/api/families?page=1&pageSize=20", token));
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("\"primaryBeneficiaryUserId\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"nationalIdHash\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DocumentReviewer_GetFamilyById_ReturnsIdentityProfileWithoutInternalOrRestrictedData()
    {
        var family = await CreateFamilyAsync();
        var token = await CreateDocumentReviewerTokenAsync();

        var response = await Client.SendAsync(GetWithToken($"/api/families/{family.Id}", token));
        var json = await response.Content.ReadAsStringAsync();
        var body = await ReadApiAsync<FamilyDto>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.Succeeded);
        Assert.NotNull(body.Data);
        Assert.Equal("أحمد علي", body.Data.HeadFullName);
        Assert.Equal(family.NationalId, body.Data.Members[0].NationalId);

        Assert.DoesNotContain("\"nationalIdHash\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"primaryBeneficiaryUserId\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"specificNeed\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"priorityScore\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"ranking\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"eligibility\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"allocation\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"payout\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DocumentReviewer_GetFamilies_ReturnsSummariesWithoutIdentityFields()
    {
        await CreateFamilyAsync();
        var token = await CreateDocumentReviewerTokenAsync();

        var response = await Client.SendAsync(GetWithToken("/api/families?page=1&pageSize=20", token));
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("\"headFullName\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"address\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"phone\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"nationalId\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"members\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"primaryBeneficiaryUserId\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"nationalIdHash\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DocumentReviewer_CannotDeactivateFamily()
    {
        var family = await CreateFamilyAsync();
        var token = await CreateDocumentReviewerTokenAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/families/{family.Id}/deactivate")
        {
            Content = JsonContent.Create(new { reason = "Unauthorized attempt" })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Beneficiary_GetOwnFamily_DoesNotExposeInternalFields()
    {
        var family = await CreateFamilyAsync();
        var token = await LoginAsync(family.Email, family.Password);

        var response = await Client.SendAsync(GetWithToken("/api/families/me", token));
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("\"nationalIdHash\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"primaryBeneficiaryUserId\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FieldOfficer_CannotReadFamilyProfile()
    {
        var family = await CreateFamilyAsync();
        var (email, password) = await CreateUserAsync(AppRoles.FieldOfficer);
        var token = await LoginAsync(email, password);

        var response = await Client.SendAsync(GetWithToken($"/api/families/{family.Id}", token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Manager_DeactivateAndReactivate_RecordsAndClearsReason()
    {
        var family = await CreateFamilyAsync();
        var token = await CreateManagerTokenAsync();

        using var deactivate = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/families/{family.Id}/deactivate")
        {
            Content = JsonContent.Create(new { reason = "Duplicate family registration" })
        };
        deactivate.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var deactivateResponse = await Client.SendAsync(deactivate);
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await db.Families
                .IgnoreQueryFilters()
                .SingleAsync(item => item.Id == family.Id);

            Assert.True(stored.IsDeleted);
            Assert.NotNull(stored.DeletedAt);
            Assert.False(string.IsNullOrWhiteSpace(stored.DeletedById));
            Assert.Equal("Duplicate family registration", stored.DeactivationReason);
        }

        var hiddenResponse = await Client.SendAsync(GetWithToken($"/api/families/{family.Id}", token));
        Assert.Equal(HttpStatusCode.NotFound, hiddenResponse.StatusCode);

        using var reactivate = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/families/{family.Id}/reactivate");
        reactivate.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var reactivateResponse = await Client.SendAsync(reactivate);
        Assert.Equal(HttpStatusCode.OK, reactivateResponse.StatusCode);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await db.Families
                .IgnoreQueryFilters()
                .SingleAsync(item => item.Id == family.Id);

            Assert.False(stored.IsDeleted);
            Assert.Null(stored.DeletedAt);
            Assert.Null(stored.DeletedById);
            Assert.Null(stored.DeactivationReason);
        }
    }

    [Fact]
    public async Task Manager_DeactivateWithoutReason_ReturnsBadRequest()
    {
        var family = await CreateFamilyAsync();
        var token = await CreateManagerTokenAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/families/{family.Id}/deactivate")
        {
            Content = JsonContent.Create(new { reason = string.Empty })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Manager_DeactivateWithWhitespaceReason_ReturnsBadRequest()
    {
        var family = await CreateFamilyAsync();
        var token = await CreateManagerTokenAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/families/{family.Id}/deactivate")
        {
            Content = JsonContent.Create(new { reason = "   " })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Manager_DeactivateWithReasonOver500Characters_ReturnsBadRequest()
    {
        var family = await CreateFamilyAsync();
        var token = await CreateManagerTokenAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/families/{family.Id}/deactivate")
        {
            Content = JsonContent.Create(new { reason = new string('x', 501) })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Beneficiary_CannotDeactivateFamily()
    {
        var family = await CreateFamilyAsync();
        var token = await LoginAsync(family.Email, family.Password);

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/families/{family.Id}/deactivate")
        {
            Content = JsonContent.Create(new { reason = "Unauthorized attempt" })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<CreatedFamily> CreateFamilyAsync()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Beneficiary);
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleOrDefaultAsync(item => item.Email == email);
            Assert.NotNull(user);
            user.IsOnboardingComplete = false;
            await db.SaveChangesAsync();
        }

        var token = await LoginAsync(email, password);
        var nationalId = NewNationalId();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/families")
        {
            Content = JsonContent.Create(new
            {
                headFullName = "أحمد علي",
                address = "١٢ شارع النيل، القاهرة",
                phone = "+201234567890",
                governorate = "القاهرة",
                members = new[]
                {
                    new
                    {
                        fullName = "أحمد علي",
                        nationalId,
                        birthDate = "1990-01-01",
                        gender = "Male",
                        relation = "Head",
                        isProvider = true,
                        isHouseholdHead = true
                    }
                }
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);
        var body = await ReadApiAsync<FamilyDto>(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(body.Succeeded);
        Assert.NotNull(body.Data);

        return new CreatedFamily(body.Data.Id, nationalId, email, password);
    }

    private async Task<string> CreateManagerTokenAsync()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Manager);
        return await LoginAsync(email, password);
    }

    private async Task<string> CreateDocumentReviewerTokenAsync()
    {
        var (email, password) = await CreateUserAsync(AppRoles.DocumentReviewer);
        return await LoginAsync(email, password);
    }

    private static string NewNationalId()
    {
        // A structurally valid ID: century 2, birth date 1990-01-01, random governorate/serial digits.
        var digits = Guid.NewGuid().ToString("N");
        var suffix = string.Concat(digits.Take(7).Select(character => (char)('0' + (character % 10))));
        return $"2900101{suffix}";
    }

    private sealed record CreatedFamily(Guid Id, string NationalId, string Email, string Password);
}
