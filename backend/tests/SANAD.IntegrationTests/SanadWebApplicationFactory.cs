using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

/// <summary>
/// Isolated in-memory host for endpoint, authentication, and authorization tests.
/// The real application still uses SQL Server.
/// </summary>
public sealed class SanadWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string WebhookSecret = "integration-tests-webhook-secret-0123456789";

    private readonly int _loginPermitLimit;
    private readonly string _environmentName;
    private readonly string _databaseName = $"SANAD_Tests_{Guid.NewGuid():N}";

    public SanadWebApplicationFactory() : this(100, "Development")
    {
    }

    internal SanadWebApplicationFactory(int loginPermitLimit)
        : this(loginPermitLimit, "Development")
    {
    }

    internal SanadWebApplicationFactory(string environmentName)
        : this(100, environmentName)
    {
    }

    private SanadWebApplicationFactory(int loginPermitLimit, string environmentName)
    {
        _loginPermitLimit = loginPermitLimit;
        _environmentName = environmentName;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environmentName);
        builder.UseSetting(
            "ConnectionStrings:Default",
            "Server=unused;Database=SANAD.Tests;Trusted_Connection=True;TrustServerCertificate=True");
        builder.UseSetting("Jwt:Secret", "integration-tests-secret-with-at-least-32-characters");
        builder.UseSetting("Jwt:Issuer", "SANAD.Tests");
        builder.UseSetting("Jwt:Audience", "SANAD.Tests.Client");
        builder.UseSetting("Jwt:ExpiryMinutes", "15");
        builder.UseSetting("Seed:SuperAdminEmail", "initial-superadmin@example.test");
        builder.UseSetting("Seed:SuperAdminPassword", "Test@12345");
        builder.UseSetting("RateLimiting:Login:PermitLimit", _loginPermitLimit.ToString());
        builder.UseSetting("Payments:Fake:WebhookSecret", WebhookSecret);

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Payments:Gateway"] = "Fake",
                ["Payments:Fake:WebhookSecret"] = WebhookSecret
            });
        });

        builder.ConfigureTestServices(services =>
        {
            var descriptorsToRemove = services
                .Where(service =>
                    service.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                    (service.ServiceType.IsGenericType &&
                     service.ServiceType.GetGenericTypeDefinition() == typeof(IDbContextOptionsConfiguration<>) &&
                     service.ServiceType.GenericTypeArguments[0] == typeof(AppDbContext)))
                .ToList();

            foreach (var descriptor in descriptorsToRemove)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }
}
