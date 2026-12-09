using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Common;
using SANAD.Application.Features.Families;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public sealed class AuditLogsEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string Url = "/api/admin/audit-logs";

    [Theory]
    [InlineData(AppRoles.Manager)]
    [InlineData(AppRoles.Auditor)]
    public async Task ManagerAndAuditor_CanReadAuditLogs(string role)
    {
        var (email, password) = await CreateUserAsync(role);
        var token = await LoginAsync(email, password);

        var response = await Client.SendAsync(GetWithToken(Url, token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(AppRoles.PayoutAuditor)]
    [InlineData(AppRoles.Treasurer)]
    [InlineData(AppRoles.DocumentReviewer)]
    [InlineData(AppRoles.FieldOfficer)]
    [InlineData(AppRoles.SuperAdmin)]
    [InlineData(AppRoles.Beneficiary)]
    [InlineData(AppRoles.Donor)]
    public async Task OtherRoles_AreForbidden(string role)
    {
        var (email, password) = await CreateUserAsync(role);
        var token = await LoginAsync(email, password);

        var response = await Client.SendAsync(GetWithToken(Url, token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AuditLogs_RequireAuthentication()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync(Url)).StatusCode);
    }

    [Fact]
    public async Task Query_FiltersByEntityAndAction()
    {
        var entityId = Guid.NewGuid();
        await SeedAuditAsync(AuditActions.CaseCreated, AuditEntityNames.Case, entityId);
        await SeedAuditAsync(AuditActions.CaseSubmitted, AuditEntityNames.Case, entityId);
        await SeedAuditAsync(AuditActions.DocumentUploaded, AuditEntityNames.Document, Guid.NewGuid());

        var (email, password) = await CreateUserAsync(AppRoles.Auditor);
        var token = await LoginAsync(email, password);

        var byEntity = await Client.SendAsync(
            GetWithToken($"{Url}?entityName=Case&entityId={entityId}", token));
        var byEntityBody = await ReadApiAsync<List<AuditLogDto>>(byEntity);

        Assert.Equal(HttpStatusCode.OK, byEntity.StatusCode);
        Assert.Equal(2, byEntityBody.Data!.Count);
        Assert.All(byEntityBody.Data, row => Assert.Equal(entityId.ToString(), row.EntityId));

        var byAction = await Client.SendAsync(
            GetWithToken($"{Url}?action={AuditActions.CaseSubmitted}", token));
        var byActionBody = await ReadApiAsync<List<AuditLogDto>>(byAction);

        Assert.Contains(byActionBody.Data!, row => row.EntityId == entityId.ToString());
        Assert.All(byActionBody.Data!, row => Assert.Equal(AuditActions.CaseSubmitted, row.Action));
    }

    [Fact]
    public async Task SensitiveFamilyIdentityRead_IsAuditedWithoutIdentityValues()
    {
        var family = await CreateFamilyAsync();
        var (managerEmail, managerPassword) = await CreateUserAsync(AppRoles.Manager);
        var managerToken = await LoginAsync(managerEmail, managerPassword);

        var response = await Client.SendAsync(GetWithToken($"/api/families/{family.Id}", managerToken));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entry = await db.Set<AuditLog>()
            .Where(row => row.Action == AuditActions.FamilyIdentityViewed &&
                          row.EntityName == AuditEntityNames.Family &&
                          row.EntityId == family.Id.ToString())
            .OrderByDescending(row => row.At)
            .FirstOrDefaultAsync();

        Assert.NotNull(entry);
        Assert.False(string.IsNullOrWhiteSpace(entry.UserId));
        Assert.DoesNotContain(family.NationalId, entry.NewValue ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("@", entry.NewValue ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("أحمد", entry.NewValue ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StaffRoleChange_IsAuditedForTheSuperAdminActor()
    {
        var (adminEmail, adminPassword) = await CreateUserAsync(AppRoles.SuperAdmin);
        var adminToken = await LoginAsync(adminEmail, adminPassword);
        var staffEmail = $"staff-{Guid.NewGuid():N}@example.test";

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/admin/staff")
        {
            Content = JsonContent.Create(new { email = staffEmail, password = "Staff@12345", role = AppRoles.FieldOfficer })
        };
        createRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResponse = await Client.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await ReadApiAsync<SANAD.Application.Features.StaffAdministration.StaffAccountDto>(createResponse);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entry = await db.Set<AuditLog>()
            .FirstOrDefaultAsync(row =>
                row.Action == AuditActions.StaffAccountCreated &&
                row.EntityId == created.Data!.Id);

        Assert.NotNull(entry);
        Assert.False(string.IsNullOrWhiteSpace(entry.UserId));
        Assert.DoesNotContain("Staff@12345", entry.NewValue ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain(staffEmail, entry.NewValue ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ScoringDraftCreation_IsAudited()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Manager);
        var token = await LoginAsync(email, password);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/scoring/rule-sets")
        {
            Content = JsonContent.Create(new
            {
                weightFinancial = 0.35m,
                weightSocial = 0.25m,
                weightHealth = 0.25m,
                weightEducation = 0.15m,
                povertyThreshold = 2000m,
                waitLambda = 0.30m,
                waitMaxDays = 60,
                pointTablesJson = "{}"
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadApiAsync<SANAD.Application.Features.ScoringRules.ScoringRuleSetDto>(response);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entry = await db.Set<AuditLog>()
            .FirstOrDefaultAsync(row =>
                row.Action == AuditActions.ScoringRuleSetCreated &&
                row.EntityId == created.Data!.Id.ToString());

        Assert.NotNull(entry);
        Assert.False(string.IsNullOrWhiteSpace(entry.UserId));
        Assert.Equal(AuditEntityNames.ScoringRuleSet, entry.EntityName);
    }

    private async Task SeedAuditAsync(string action, string entityName, Guid entityId)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Set<AuditLog>().Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = null,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            At = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private async Task<CreatedFamily> CreateFamilyAsync()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Beneficiary);
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(item => item.Email == email);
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
        Assert.NotNull(body.Data);
        return new CreatedFamily(body.Data!.Id, nationalId);
    }

    private static string NewNationalId()
    {
        // A structurally valid ID: century 2, birth date 1990-01-01, random governorate/serial digits.
        var digits = Guid.NewGuid().ToString("N");
        var suffix = string.Concat(digits.Take(7).Select(character => (char)('0' + (character % 10))));
        return $"2900101{suffix}";
    }

    private sealed record CreatedFamily(Guid Id, string NationalId);
}
