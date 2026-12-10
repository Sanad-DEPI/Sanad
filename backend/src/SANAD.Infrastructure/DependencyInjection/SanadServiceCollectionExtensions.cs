using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SANAD.Application.Common;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Auth;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.CurrentUser;
using SANAD.Application.Features.Documents;
using SANAD.Application.Features.Families;
using SANAD.Application.Features.Payouts;
using SANAD.Application.Features.Scoring;
using SANAD.Application.Features.ScoringRules;
using SANAD.Application.Features.SpecificNeeds;
using SANAD.Application.Features.StaffAdministration;
using SANAD.Infrastructure.Configuration;
using SANAD.Infrastructure.Identity;
using SANAD.Infrastructure.Persistence;
using SANAD.Infrastructure.Persistence.Repositories;
using SANAD.Infrastructure.Services;
using SANAD.Infrastructure.Storage;

namespace SANAD.Infrastructure.DependencyInjection;

/// <summary>
/// Shared service registration used by both the API host and the hand-run demo seeder
/// (backend/tools/SANAD.Seed), so the two cannot drift apart. HTTP-only concerns
/// (authentication scheme, authorization policies, CORS, rate limiting, Swagger)
/// stay in the API.
/// </summary>
public static class SanadServiceCollectionExtensions
{
    public static IServiceCollection AddSanadServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        TimeProvider? timeProvider = null)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString);
            options.AddInterceptors(sp.GetRequiredService<AuditLogAppendOnlyInterceptor>());
        });
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => options.ExpiryMinutes > 0, "Jwt:ExpiryMinutes must be greater than zero.")
            .ValidateOnStart();
        services.AddOptions<RefreshTokenOptions>()
            .Bind(configuration.GetSection(RefreshTokenOptions.SectionName))
            .Validate(options => options.LifetimeDays > 0, "RefreshToken:LifetimeDays must be greater than zero.")
            .ValidateOnStart();
        services.AddOptions<EncryptionOptions>()
            .Bind(configuration.GetSection(EncryptionOptions.SectionName));

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IRefreshTokenStore, IdentityRefreshTokenStore>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IStaffAdministrationService, StaffAdministrationService>();
        services.AddScoped<IStaffAccountStore, IdentityStaffAccountStore>();
        services.AddHostedService<ExpiredRefreshTokenCleanupService>();
        services.AddScoped<ICurrentUserReader, CurrentUserReader>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IFamilyRepository, FamilyRepository>();
        services.AddScoped<ICaseRepository, CaseRepository>();
        services.AddSingleton<IEncryptionService, AesEncryptionService>();
        services.AddScoped<ICaseService, CaseService>();
        services.AddScoped<IFamilyService, FamilyService>();

        services.AddSingleton(timeProvider ?? TimeProvider.System);
        services.AddSingleton(
            configuration.GetSection(PayoutOptions.SectionName).Get<PayoutOptions>() ?? new PayoutOptions());
        services.AddScoped<IPayoutRepository, PayoutRepository>();
        services.AddScoped<IPayoutService, PayoutService>();
        services.AddScoped<IAllocationRepository, AllocationRepository>();
        services.AddScoped<IAllocationService, AllocationService>();
        services.AddScoped<IAllocationReleaseService, AllocationReleaseService>();

        services.AddScoped<IScoringRuleSetRepository, ScoringRuleSetRepository>();
        services.AddScoped<IScoringRuleSetService, ScoringRuleSetService>();
        services.AddScoped<IScoreResultRepository, ScoreResultRepository>();
        services.AddScoped<IScoringService, ScoringService>();
        services.AddHostedService<ScoringRefreshWorker>();
        services.AddModule5Core(configuration);

        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IDocumentReadinessService, DocumentReadinessService>();
        services.AddSingleton<IFileStorage>(sp =>
            new LocalFileStorage(
                sp.GetRequiredService<IConfiguration>()["Storage:DocumentsRoot"]
                ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "sanad-files")));

        services.AddDonationsModule(configuration, environment);

        services.AddScoped<ISpecificNeedRepository, SpecificNeedRepository>();
        services.AddScoped<ISpecificNeedService, SpecificNeedService>();

        return services;
    }
}
