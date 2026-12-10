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

builder.Services.AddSanadServices(builder.Configuration, builder.Environment);

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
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

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:5173", "http://localhost:5174"];
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddHealthChecks();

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
