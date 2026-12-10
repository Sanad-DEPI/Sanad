using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SANAD.API.Authorization;
using SANAD.API.Configuration;
using SANAD.API.Middleware;
using SANAD.Application.Common;
using SANAD.Application.Features.Auth;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.CurrentUser;
using SANAD.Application.Features.Families;

using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Payouts;


using SANAD.Application.Features.StaffAdministration;
using SANAD.Infrastructure;

using SANAD.Infrastructure.Configuration;
using SANAD.Infrastructure.DependencyInjection;
using SANAD.Infrastructure.Identity;
using SANAD.Infrastructure.Persistence;
using SANAD.Infrastructure.Persistence.Repositories;
using SANAD.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .SelectMany(entry => entry.Value!.Errors.Select(error => $"{entry.Key}: {error.ErrorMessage}"))
            .ToArray();

        return new BadRequestObjectResult(ApiResponse<object>.Fail("Validation failed.", errors));
    };
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "SANAD API", Version = "v1" });
    options.OperationFilter<SANAD.API.Swagger.EndpointSummaryOperationFilter>();
    options.OperationFilter<SANAD.API.Swagger.AuthorizationResponsesOperationFilter>();

    // The controller XML comments document each endpoint in the generated API description.
    var xmlDocumentation = Path.Combine(AppContext.BaseDirectory, "SANAD.API.xml");
    if (File.Exists(xmlDocumentation))
    {
        options.IncludeXmlComments(xmlDocumentation);
    }
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the JWT access token returned by POST /api/auth/login."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            []
        }
    });
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    options.UseSqlServer(connectionString);
    options.AddInterceptors(sp.GetRequiredService<AuditLogAppendOnlyInterceptor>());
});
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

builder.Services.AddIdentityCore<ApplicationUser>(options =>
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

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(options => options.ExpiryMinutes > 0, "Jwt:ExpiryMinutes must be greater than zero.")
    .ValidateOnStart();
builder.Services
    .AddOptions<RefreshTokenOptions>()
    .Bind(builder.Configuration.GetSection(RefreshTokenOptions.SectionName))
    .Validate(options => options.LifetimeDays > 0, "RefreshToken:LifetimeDays must be greater than zero.")
    .ValidateOnStart();
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
builder.Services.AddOptions<EncryptionOptions>().Bind(builder.Configuration.GetSection(EncryptionOptions.SectionName));
if (string.IsNullOrWhiteSpace(jwt.Secret) || Encoding.UTF8.GetByteCount(jwt.Secret) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Secret must contain at least 32 bytes. Set Jwt__Secret in the environment or use dotnet user-secrets.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        AuthorizationPolicies.StaffAdministration,
        policy => policy.RequireRole(SANAD.Domain.Constants.AppRoles.SuperAdmin));
    options.AddPolicy(
        AuthorizationPolicies.CompletedBeneficiaryOnboarding,
        policy => policy.AddRequirements(new CompletedBeneficiaryOnboardingRequirement()));
    // Audit log reads are approved for Manager and Auditor only. The Auditor gains nothing else.
    options.AddPolicy(
        AuthorizationPolicies.AuditLogAccess,
        policy => policy.RequireRole(SANAD.Domain.Constants.AppRoles.AuditLogReaders));
});
builder.Services.AddScoped<IAuthorizationHandler, CompletedBeneficiaryOnboardingHandler>();

var loginRateLimit = builder.Configuration
    .GetSection(LoginRateLimitOptions.SectionName)
    .Get<LoginRateLimitOptions>() ?? new LoginRateLimitOptions();
if (loginRateLimit.PermitLimit <= 0 || loginRateLimit.WindowSeconds <= 0)
{
    throw new InvalidOperationException("Login rate-limit values must be greater than zero.");
}

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = loginRateLimit.PermitLimit,
                Window = TimeSpan.FromSeconds(loginRateLimit.WindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            ApiResponse<object>.Fail("Too many authentication attempts. Try again later."),
            cancellationToken);
    };
});

builder.Services.AddScoped<IIdentityService, IdentityService>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IRefreshTokenStore, IdentityRefreshTokenStore>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IStaffAdministrationService, StaffAdministrationService>();
builder.Services.AddScoped<IStaffAccountStore, IdentityStaffAccountStore>();
builder.Services.AddHostedService<ExpiredRefreshTokenCleanupService>();
builder.Services.AddScoped<ICurrentUserReader, CurrentUserReader>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IFamilyRepository, FamilyRepository>();
builder.Services.AddScoped<ICaseRepository, CaseRepository>();
builder.Services.AddSingleton<IEncryptionService, AesEncryptionService>();
builder.Services.AddScoped<ICaseService, CaseService>();
builder.Services.AddScoped<IFamilyService, FamilyService>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(
    builder.Configuration.GetSection(PayoutOptions.SectionName).Get<PayoutOptions>() ?? new PayoutOptions());
builder.Services.AddScoped<IPayoutRepository, PayoutRepository>();
builder.Services.AddScoped<IPayoutService, PayoutService>();
builder.Services.AddScoped<IAllocationRepository, AllocationRepository>();
builder.Services.AddScoped<IAllocationService, AllocationService>();
builder.Services.AddScoped<IAllocationReleaseService, AllocationReleaseService>();


builder.Services.AddScoped<SANAD.Application.Features.ScoringRules.IScoringRuleSetRepository, SANAD.Infrastructure.Persistence.Repositories.ScoringRuleSetRepository>();
builder.Services.AddScoped<SANAD.Application.Features.ScoringRules.IScoringRuleSetService, SANAD.Application.Features.ScoringRules.ScoringRuleSetService>();
builder.Services.AddScoped<SANAD.Application.Features.Scoring.IScoreResultRepository, SANAD.Infrastructure.Persistence.Repositories.ScoreResultRepository>();
builder.Services.AddScoped<SANAD.Application.Features.Scoring.IScoringService, SANAD.Application.Features.Scoring.ScoringService>();
builder.Services.AddHostedService<SANAD.Infrastructure.Services.ScoringRefreshWorker>();
builder.Services.AddModule5Core(builder.Configuration);
builder.Services.AddSingleton(
builder.Configuration.GetSection(PayoutOptions.SectionName).Get<PayoutOptions>() ?? new PayoutOptions());
builder.Services.AddScoped<IPayoutRepository, PayoutRepository>();
builder.Services.AddScoped<IPayoutService, PayoutService>();
builder.Services.AddScoped<SANAD.Application.Features.Documents.IDocumentRepository, SANAD.Infrastructure.Persistence.Repositories.DocumentRepository>();
builder.Services.AddScoped<SANAD.Application.Features.Documents.IDocumentService, SANAD.Application.Features.Documents.DocumentService>();
builder.Services.AddScoped<SANAD.Application.Features.Documents.IDocumentReadinessService, SANAD.Application.Features.Documents.DocumentReadinessService>();
builder.Services.AddSingleton<SANAD.Application.Features.Documents.IFileStorage>(sp =>
    new SANAD.Infrastructure.Storage.LocalFileStorage(
        sp.GetRequiredService<IConfiguration>()["Storage:DocumentsRoot"]
        ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "sanad-files")));

builder.Services.AddDonationsModule(builder.Configuration, builder.Environment);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:5173", "http://localhost:5174"];
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddHealthChecks();

builder.Services.AddScoped<SANAD.Application.Features.SpecificNeeds.ISpecificNeedRepository, SANAD.Infrastructure.Persistence.Repositories.SpecificNeedRepository>();
builder.Services.AddScoped<SANAD.Application.Features.SpecificNeeds.ISpecificNeedService, SANAD.Application.Features.SpecificNeeds.SpecificNeedService>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var logger = scope.ServiceProvider
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("SANAD.Infrastructure.Identity.IdentitySeeder");

    var superAdmin = new SuperAdminSeedOptions(
        builder.Configuration["Seed:SuperAdminEmail"] ?? string.Empty,
        builder.Configuration["Seed:SuperAdminPassword"] ?? string.Empty);

    ManagerSeedOptions? manager = null;
    if (app.Environment.IsDevelopment())
    {
        var email = builder.Configuration["Seed:ManagerEmail"];
        var password = builder.Configuration["Seed:ManagerPassword"];
        if (!string.IsNullOrWhiteSpace(email) || !string.IsNullOrWhiteSpace(password))
        {
            manager = new ManagerSeedOptions(email ?? string.Empty, password ?? string.Empty);
        }
    }

    await IdentitySeeder.SeedAsync(roleManager, userManager, superAdmin, manager, logger);
}

app.Run();

public partial class Program
{
}
