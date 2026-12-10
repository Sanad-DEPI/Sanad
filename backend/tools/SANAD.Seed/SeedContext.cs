using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SANAD.Application.Common;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Auth;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Documents;
using SANAD.Application.Features.Families;
using SANAD.Application.Features.Module5;
using SANAD.Application.Features.Payouts;
using SANAD.Application.Features.Scoring;
using SANAD.Application.Features.ScoringRules;
using SANAD.Application.Features.SpecificNeeds;
using SANAD.Application.Features.StaffAdministration;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Infrastructure.Identity;
using SANAD.Infrastructure.Persistence;
using SANAD.Infrastructure.Services;

namespace SANAD.Seed;

/// <summary>
/// Drives the Application services to build the demo database. Every state
/// change goes through a service; the DbContext is used only for read-only
/// verification at the end (and the master-database drop in Program.cs).
/// Services are resolved in a fresh scope per step so no tracked entity leaks
/// between service calls.
/// </summary>
public sealed partial class SeedContext(
    IServiceProvider provider,
    SeedClock clock,
    SeedReport report,
    IReadOnlyList<DemoAccounts.Account> accountList,
    Random rng)
{
    private readonly Dictionary<string, string> _userIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Guid> _categories = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CaseSeed> _cases = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Guid> _payouts = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Guid> _succeededDonationIds = [];
    private readonly List<Guid> _failedDonationIds = [];
    private readonly List<Guid> _pendingDonationIds = [];
    private readonly List<Guid> _refundedDonationIds = [];
    private Guid? _refundReviewDonationId;
    private Guid? _refundPendingDonationId;
    private Guid? _guestDonationId;
    private Guid? _allocatedThenRefundedDonationId;
    private Guid _ruleSetActiveId;
    private Guid _ruleSetDraftId;
    private Guid _ruleSetRejectedId;
    private Guid _ruleSetAwaitingId;

    public bool IsAlreadySeeded { get; private set; }

    private sealed record CaseSeed(
        string Code,
        string Email,
        Guid FamilyId,
        Guid CaseId,
        Dictionary<Guid, Guid> MemberDocIds,
        Dictionary<string, Guid> DocsByKey);

    // The pivot date: all demo history is created on/after this date by moving
    // the SeedClock, and finishes ten minutes before "now" so the pending
    // donation (30-minute expiry) and queued notifications are still live.
    private static readonly DateTimeOffset Pivot = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Finish = new(2026, 12, 10, 11, 50, 0, TimeSpan.Zero);

    private IServiceScope Scope() => provider.CreateScope();

    private async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> work)
    {
        using var scope = Scope();
        return await work(scope.ServiceProvider);
    }

    private async Task InScope(Func<IServiceProvider, Task> work)
    {
        using var scope = Scope();
        await work(scope.ServiceProvider);
    }

    private static T Get<T>(IServiceProvider services) where T : notnull =>
        services.GetRequiredService<T>();

    private static void Require(ApiResponse<object> response, string what)
    {
        // Helper overloads below are used instead; this one keeps messages uniform.
        if (!response.Succeeded)
        {
            throw new InvalidOperationException($"{what} failed: {response.Message}");
        }
    }

    private static void Require<T>(ApiResponse<T> response, string what)
    {
        if (!response.Succeeded || response.Data is null)
        {
            throw new InvalidOperationException($"{what} failed: {response.Message}");
        }
    }

    private static T RequireData<T>(ApiResponse<T> response, string what) where T : class
    {
        if (!response.Succeeded || response.Data is null)
        {
            throw new InvalidOperationException($"{what} failed: {response.Message}");
        }

        return response.Data;
    }

    private static void RequireOk(ServiceResult<object> result, string what)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"{what} failed: {result.Error}");
        }
    }

    private static string UserId(string email) => throw new NotSupportedException();

    private string IdOf(string email) =>
        _userIds.TryGetValue(email, out var id)
            ? id
            : throw new InvalidOperationException($"Unknown demo account {email}.");

    private static IReadOnlyCollection<string> Roles(params string[] roles) => roles;

    private void At(DateTimeOffset when) => clock.Set(when);

    private void AdvanceDays(double days) => clock.Advance(TimeSpan.FromDays(days));

    // ---------------------------------------------------------------- identity

    public async Task SeedIdentityAsync()
    {
        using var scope = Scope();
        var sp = scope.ServiceProvider;
        var userManager = Get<UserManager<ApplicationUser>>(sp);
        var roleManager = Get<RoleManager<IdentityRole>>(sp);
        var loggerFactory = Get<ILoggerFactory>(sp);
        var logger = loggerFactory.CreateLogger("SANAD.Seed.Identity");

        var superAdmin = DemoAccounts.Staff("superadmin@sanad.com");
        await IdentitySeeder.SeedAsync(
            roleManager,
            userManager,
            new SuperAdminSeedOptions(superAdmin.Email, superAdmin.Password),
            new ManagerSeedOptions("manager@sanad.com", DemoAccounts.ManagerPassword),
            logger);

        var existing = await userManager.FindByEmailAsync("family01@sanad.com");
        if (existing is not null)
        {
            IsAlreadySeeded = true;
            foreach (var account in accountList)
            {
                var user = await userManager.FindByEmailAsync(account.Email);
                if (user is not null)
                {
                    _userIds[account.Email] = user.Id;
                }
            }

            Console.WriteLine("Database already contains demo data; a second run without --reset adds nothing.");
            return;
        }

        var staffAdmin = Get<IStaffAdministrationService>(sp);
        var identity = Get<IIdentityService>(sp);
        var superAdminId = (await userManager.FindByEmailAsync(superAdmin.Email))!.Id;
        _userIds[superAdmin.Email] = superAdminId;

        // Staff (manager@ already exists from IdentitySeeder; skip re-create).
        foreach (var account in accountList.Where(a => a.Email != superAdmin.Email))
        {
            if (string.Equals(account.Email, "manager@sanad.com", StringComparison.OrdinalIgnoreCase))
            {
                var user = await userManager.FindByEmailAsync(account.Email);
                _userIds[account.Email] = user!.Id;
                continue;
            }

            if (AppRoles.StaffAdministration.Contains(account.Role))
            {
                var existingStaff = await userManager.FindByEmailAsync(account.Email);
                if (existingStaff is not null)
                {
                    _userIds[account.Email] = existingStaff.Id;
                    continue;
                }

                var created = await staffAdmin.CreateAsync(
                    new CreateStaffAccountRequest { Email = account.Email, Password = account.Password, Role = account.Role },
                    actorUserId: superAdminId);
                if (!created.Succeeded)
                {
                    throw new InvalidOperationException($"Creating staff {account.Email} failed: {created.Error}");
                }

                _userIds[account.Email] = created.Data!.Id;
            }
            else if (AppRoles.PublicRegistration.Contains(account.Role))
            {
                var existingPublic = await userManager.FindByEmailAsync(account.Email);
                if (existingPublic is not null)
                {
                    _userIds[account.Email] = existingPublic.Id;
                    if (!existingPublic.EmailConfirmed)
                    {
                        existingPublic.EmailConfirmed = true;
                        await userManager.UpdateAsync(existingPublic);
                    }

                    continue;
                }

                var registered = await identity.RegisterAsync(account.Email, account.Password, account.Role);
                if (!registered)
                {
                    throw new InvalidOperationException($"Registering {account.Email} failed.");
                }

                var user = await userManager.FindByEmailAsync(account.Email);
                _userIds[account.Email] = user!.Id;
                // Donors/beneficiaries must be able to log in immediately.
                user.EmailConfirmed = true;
                await userManager.UpdateAsync(user);
            }
        }

        // One deactivated staff account (demonstrates SuperAdmin "deactivate").
        var deactivated = await staffAdmin.SetActiveAsync(
            _userIds["auditor2@sanad.com"], false, actorUserId: superAdminId);
        if (!deactivated.Succeeded)
        {
            throw new InvalidOperationException($"Deactivating auditor2 failed: {deactivated.Error}");
        }

        // Demonstrate a role change on a throwaway account (created DocumentReviewer,
        // changed to FieldOfficer, deactivated). Skipped if a previous partial
        // run already created it.
        var demoCreateSucceeded = false;
        if (await userManager.FindByEmailAsync("demo.temp@sanad.com") is null)
        {
            var demoCreate = await staffAdmin.CreateAsync(
                new CreateStaffAccountRequest
                {
                    Email = "demo.temp@sanad.com",
                    Password = DemoAccounts.ManagerPassword,
                    Role = AppRoles.DocumentReviewer,
                },
                actorUserId: superAdminId);
            demoCreateSucceeded = demoCreate.Succeeded;
            if (demoCreate.Succeeded)
            {
                await staffAdmin.ChangeRoleAsync(
                    demoCreate.Data!.Id,
                    new ChangeStaffRoleRequest { Role = AppRoles.FieldOfficer },
                    actorUserId: superAdminId);
                await staffAdmin.SetActiveAsync(demoCreate.Data.Id, false, actorUserId: superAdminId);
            }
        }
        else
        {
            demoCreateSucceeded = true;
        }

        foreach (var account in accountList)
        {
            if (!_userIds.ContainsKey(account.Email))
            {
                var user = await userManager.FindByEmailAsync(account.Email);
                if (user is not null)
                {
                    _userIds[account.Email] = user.Id;
                }
            }
        }

        report.Add("S01", "superadmin@sanad.com", "SuperAdmin can log in", "seeded via IdentitySeeder", reached: true);
        report.Add("S02", "auditor2@sanad.com", "one deactivated staff account", "auditor2 deactivated", reached: true);
        report.Add("S03", "demo.temp@sanad.com", "role change + deactivate demonstrated", "created as DocumentReviewer, role changed to FieldOfficer, deactivated", reached: demoCreateSucceeded);
    }

    // ------------------------------------------------------------- rule sets

    private static CreateScoringRuleSetRequest RuleRequest(decimal poverty, decimal lambda = 0.5m, int waitMax = 180, decimal threshold = 50m) => new()
    {
        WeightFinancial = 0.40m,
        WeightSocial = 0.25m,
        WeightHealth = 0.20m,
        WeightEducation = 0.15m,
        PovertyThreshold = poverty,
        WaitLambda = lambda,
        WaitMaxDays = waitMax,
        BaseScoreThreshold = threshold,
        PointTablesJson = JsonSerializer.Serialize(new ScoringPointTables()),
    };

    public async Task SeedRuleSetsAsync()
    {
        At(Pivot);
        await InScope(async sp =>
        {
            var manager = IdOf("manager@sanad.com");
            var auditor = IdOf("auditor@sanad.com");
            var service = Get<IScoringRuleSetService>(sp);

            // Active rule set: created by Manager, Approved by Auditor -> activates
            // immediately (there is no separate Manager approve/activate step in code).
            var active = await service.CreateAsync(RuleRequest(1500m), manager);
            var reviewed = await service.ReviewAsync(
                active.Id,
                new ReviewScoringRuleSetRequest { Outcome = ScoringReviewOutcome.Approved, Comments = "Weights and point tables verified against FR-SC-8." },
                auditor);
            _ruleSetActiveId = reviewed!.Id;

            // Draft (never reviewed).
            var draft = await service.CreateAsync(RuleRequest(1600m), manager);
            _ruleSetDraftId = draft.Id;

            // Rejected by Auditor.
            var rejected = await service.CreateAsync(RuleRequest(1700m), manager);
            await service.ReviewAsync(
                rejected.Id,
                new ReviewScoringRuleSetRequest { Outcome = ScoringReviewOutcome.Rejected, Comments = "Poverty threshold needs revalidation before use." },
                auditor);
            _ruleSetRejectedId = rejected.Id;

            // "Awaiting approval" in the task list. In code an Approved review
            // activates at once, so the only reachable pre-activation state is
            // Draft (awaiting Auditor review). We keep a second draft edited via
            // UpdateDraftAsync to demonstrate the edit-clears-review path, and
            // report the mapping in SEED_REPORT.md.
            var awaiting = await service.CreateAsync(RuleRequest(1800m), manager);
            var edited = await service.UpdateDraftAsync(
                awaiting.Id,
                new UpdateScoringRuleSetRequest
                {
                    WeightFinancial = 0.40m, WeightSocial = 0.25m, WeightHealth = 0.20m, WeightEducation = 0.15m,
                    PovertyThreshold = 1850m, WaitLambda = 0.5m, WaitMaxDays = 180, BaseScoreThreshold = 50m,
                    PointTablesJson = active.PointTablesJson,
                },
                manager);
            _ruleSetAwaitingId = edited!.Id;
        });

        report.Add("R01", "auditor@sanad.com", "active rule set", $"v{_ruleSetActiveId:D}", reached: _ruleSetActiveId != Guid.Empty);
        report.Add("R02", "manager@sanad.com", "draft rule set (no review)", $"v{_ruleSetDraftId:D}", reached: true);
        report.Add("R03", "auditor@sanad.com", "rule set rejected by Auditor", $"v{_ruleSetRejectedId:D}", reached: true);
        report.Add("R04", "manager@sanad.com", "awaiting approval", "unreachable as a distinct state: Approved review activates immediately; seeded as an edited draft awaiting Auditor review", reached: false);
    }
}
