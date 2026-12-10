using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
using SANAD.Infrastructure.Configuration;
using SANAD.Infrastructure.DependencyInjection;
using SANAD.Infrastructure.Identity;
using SANAD.Infrastructure.Persistence;
using SANAD.Seed;

// ---------------------------------------------------------------------------
// SANAD demo-data seeder (hand-run console tool).
//
// Safety: refuses to run in Production or against a non-local SQL Server.
// --reset additionally requires typing the database name.
//
// All data is created through the Application services (the same services the
// API uses, registered through the shared AddSanadServices extension). This
// program never sets statuses, ledger entries, scores or history directly in
// the database. Read-only verification at the end uses AppDbContext queries.
// ---------------------------------------------------------------------------

if (args.Contains("--help") || args.Contains("-h"))
{
    Console.WriteLine(
        """
        Usage: dotnet run --project backend/tools/SANAD.Seed [options]

        Options:
          --reset                    Drop, migrate and re-seed the database.
                                     Requires typing the database name.
          --no-report                Do not print/save SEED_REPORT.md.
          --docs-root <path>         Override Storage:DocumentsRoot storage.

        The seeder reads backend/src/SANAD.API/appsettings.json plus
        appsettings.Development.json (and environment variables), exactly like
        the API, so it uses the same connection string, encryption keys and
        document storage root. It refuses to run when the environment is
        Production or the SQL Server is not local.
        """);
    return 0;
}

var reset = args.Contains("--reset");
var writeReport = !args.Contains("--no-report");

var apiProjectDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "SANAD.API"));
if (!Directory.Exists(apiProjectDir))
{
    apiProjectDir = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "src", "SANAD.API"));
}

var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
    ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? "Development";

var configurationBuilder = new ConfigurationBuilder()
    .SetBasePath(apiProjectDir)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables();

var configuration = configurationBuilder.Build();

if (string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase)
    || string.Equals(configuration["ASPNETCORE_ENVIRONMENT"], "Production", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Refusing to run: the environment is Production.");
    return 1;
}

var jwtSecret = configuration["Jwt:Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret) || System.Text.Encoding.UTF8.GetByteCount(jwtSecret) < 32)
{
    Console.Error.WriteLine(
        "Refusing to run: Jwt:Secret must contain at least 32 bytes " +
        "(set Jwt__Secret in the environment or in user-secrets, like the API).");
    return 1;
}

var connectionString = configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

var databaseName = GetDatabaseName(connectionString);
if (!IsLocalSqlServer(connectionString))
{
    Console.Error.WriteLine(
        $"Refusing to run: the SQL Server in the connection string is not local (database '{databaseName}').");
    return 1;
}

// Force the fake gateway only; never Paymob.
configuration = new ConfigurationBuilder()
    .AddConfiguration(configuration)
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Payments:Gateway"] = "Fake",
        ["Payments:Fake:WebhookSecret"] = "demo-seed-webhook-secret-0123456789abcdef",
        ["Payments:Fake:PaymentBaseUrl"] = "http://localhost:5174/payments/fake",
        ["Payments:Paymob:SecretKey"] = string.Empty,
        ["Payments:Paymob:PublicKey"] = string.Empty,
        ["Payments:Paymob:HmacSecret"] = string.Empty,
        ["Payments:Paymob:IntegrationId"] = "0",
    })
    .Build();

if (reset)
{
    Console.Write($"--reset will DROP database '{databaseName}'. Type the database name to continue: ");
    var typed = Console.ReadLine()?.Trim();
    if (!string.Equals(typed, databaseName, StringComparison.OrdinalIgnoreCase))
    {
        Console.Error.WriteLine("Aborted: the typed name does not match the database name.");
        return 1;
    }
}

var clock = new SeedClock(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));

// Docs root: same as the API (Storage:DocumentsRoot, else sanad-files next to
// the solution). The API default resolves from its own base directory; for the
// seeder we resolve against the repo layout so both point at the same folder.
var docsRootOverride = GetOptionValue(args, "--docs-root");
var docsRoot = docsRootOverride
    ?? configuration["Storage:DocumentsRoot"]
    ?? Path.GetFullPath(Path.Combine(apiProjectDir, "..", "..", "..", "sanad-files"));
configuration = new ConfigurationBuilder()
    .AddConfiguration(configuration)
    .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:DocumentsRoot"] = docsRoot })
    .Build();

// Minimal host environment so AddSanadServices/AddDonationsModule work outside
// the web host. Fake gateway is enabled because the environment is Development.
var hostEnvironment = new StubHostEnvironment(environmentName);

var services = new ServiceCollection();
services.AddLogging(logging => logging.AddConsole().SetMinimumLevel(LogLevel.Warning));
// Identity's default token providers need Data Protection, which the web host
// normally registers. Without a host this console tool must add it explicitly
// (ephemeral keys are fine: demo tokens are never validated across processes).
services.AddDataProtection();
services.AddAuthenticationCore();
// DocumentService (and others) take IConfiguration, which the web host
// registers automatically; a bare ServiceCollection must add it explicitly.
services.AddSingleton<IConfiguration>(configuration);
services.AddSanadServices(configuration, hostEnvironment, clock);
// Replace the shared email sender / gateway registrations with seeder-local
// fakes: mock email only, fake gateway only (Paymob already blanked above,
// but remove any Paymob descriptor defensively).
RemoveService(services, typeof(IEmailSender));
services.AddScoped<IEmailSender, SeedMockEmailSender>();
for (var i = services.Count - 1; i >= 0; i--)
{
    var descriptor = services[i];
    if (descriptor.ServiceType == typeof(IPaymentGateway)
        && descriptor.ImplementationType is not null
        && descriptor.ImplementationType.Name.Contains("Paymob", StringComparison.OrdinalIgnoreCase))
    {
        services.RemoveAt(i);
    }
}
// The API's fake gateway needs a webhook secret; the in-memory config above
// supplies one, and simulation is enabled outside Production. Add one explicit
// seeder fake gateway instance so donation confirmation never calls Paymob.
services.AddSingleton<IPaymentGateway>(new SeedFakePaymentGateway());

// NOTE: the drop runs after the provider is built (it only needs a raw
// master-database connection) but before any scope is opened.
if (reset)
{
    Console.WriteLine($"Dropping database '{databaseName}' ...");
    var masterConnection = ReplaceDatabase(connectionString, "master");
    var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(masterConnection).Options;
    await using var master = new AppDbContext(options);
    // QUOTENAME/DROP DATABASE cannot take parameters, and the typed name was
    // already matched exactly above; embed the quoted identifier literally.
    var quoted = databaseName.Replace("]", "]]", StringComparison.Ordinal);
    await master.Database.ExecuteSqlRawAsync(
        $"IF DB_ID(N'{databaseName.Replace("'", "''", StringComparison.Ordinal)}') IS NOT NULL BEGIN ALTER DATABASE [{quoted}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{quoted}]; END");
}

var provider = services.BuildServiceProvider();

// --- Database: migrate ------------------------------------------------------
using (var scope = provider.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    Console.WriteLine($"Migrating database '{databaseName}' ...");
    await db.Database.MigrateAsync();
}

// --- Seed ------------------------------------------------------------------
var report = new SeedReport();
var ctx = new SeedContext(
    provider,
    clock,
    report,
    accountList: DemoAccounts.StaffAndDonors.Concat(DemoAccounts.Beneficiaries(ScenarioData.Families)).ToList(),
    rng: new Random(20260101));

try
{
    await ctx.SeedIdentityAsync();
    if (ctx.IsAlreadySeeded)
    {
        report.Add("SKIP", "all", "database already seeded", "nothing added (idempotent second run)", reached: true);
    }
    else
    {
        await ctx.SeedRuleSetsAsync();
        await ctx.SeedCasesAndNeedsAsync();
        await ctx.SeedDonationsAllocationAndPayoutsAsync();
        await ctx.SeedPausesWithdrawalsRefundsAndNotificationsAsync();
        await ctx.VerifyAsync();
    }
}
catch (Exception ex)
{
    report.Add("FATAL", "—", "seed completed", ex.Message, reached: false);
    Console.Error.WriteLine($"Seed failed: {ex}");
}

report.Finish(databaseName, environmentName);
// Keep the committed DEMO_ACCOUNTS.md in sync with the account list.
await DemoAccountsFile.WriteAsync(ScenarioData.Families);
if (writeReport)
{
    var reportPath = Path.Combine(AppContext.BaseDirectory, "SEED_REPORT.md");
    await File.WriteAllTextAsync(reportPath, report.ToMarkdown());
    // Also drop a copy next to the tool source so it is easy to find.
    var toolDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
    await File.WriteAllTextAsync(Path.Combine(toolDir, "SEED_REPORT.md"), report.ToMarkdown());
    Console.WriteLine($"\nReport saved to {reportPath}");
}
Console.WriteLine(report.ToMarkdown());
return report.HasFailures ? 1 : 0;

// ---------------------------------------------------------------------------
static string? GetOptionValue(string[] args, string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

static string GetDatabaseName(string connectionString)
{
    var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
    return builder.InitialCatalog;
}

static string ReplaceDatabase(string connectionString, string database)
{
    var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString)
    {
        InitialCatalog = database
    };
    return builder.ConnectionString;
}

static bool IsLocalSqlServer(string connectionString)
{
    var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
    var server = builder.DataSource.Trim();
    if (string.IsNullOrWhiteSpace(server))
    {
        return false;
    }

    var host = server.Split(',')[0].Split('\\')[0].Trim();
    return host.Equals(".", StringComparison.OrdinalIgnoreCase)
        || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        || host.Equals("(localdb)", StringComparison.OrdinalIgnoreCase)
        || host.StartsWith("(localdb)\\", StringComparison.OrdinalIgnoreCase)
        || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)
        || host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
        || host.Equals("::1", StringComparison.OrdinalIgnoreCase);
}

static void RemoveService(IServiceCollection services, Type serviceType)
{
    for (var i = services.Count - 1; i >= 0; i--)
    {
        if (services[i].ServiceType == serviceType)
        {
            services.RemoveAt(i);
        }
    }
}

/// <summary>Controllable clock: services that use TimeProvider see seed time.</summary>
public sealed class SeedClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Set(DateTimeOffset value) => _now = value;

    public void Advance(TimeSpan span) => _now = _now.Add(span);
}

/// <summary>Minimal IHostEnvironment for AddSanadServices outside a web host.</summary>
public sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = environmentName;

    public string ApplicationName { get; set; } = "SANAD.Seed";

    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

    public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
        new Microsoft.Extensions.FileProviders.NullFileProvider();
}

/// <summary>Mock email: records sends, never performs network calls.</summary>
public sealed class SeedMockEmailSender : IEmailSender
{
    public static readonly List<EmailMessage> Sent = [];

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Extra fake gateway used only by the seeder. The API's own FakeGateway is
/// already registered by AddDonationsModule and cannot be removed here
/// without changing API behaviour, so the seeder relies on it for payment
/// creation and simulation. To produce a RefundReview donation, SeedContext
/// builds a DonationService with a deliberately failing gateway (this type
/// with <see cref="FailRefunds"/> set) instead of the DI one.
/// </summary>
public sealed class SeedFakePaymentGateway(bool failRefunds = false) : IPaymentGateway
{
    public bool FailRefunds { get; set; } = failRefunds;

    public string Name => "FakeGateway";

    public bool SupportsSimulation => true;

    public Task<GatewayPaymentSession> CreatePaymentAsync(GatewayPaymentRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GatewayPaymentSession(
            $"fake-seed-{request.DonationId:N}",
            $"http://localhost:5174/payments/fake/fake-seed-{request.DonationId:N}"));

    public GatewayWebhookEvent? VerifyAndParseWebhook(string payload, IReadOnlyDictionary<string, string> parameters) => null;

    public Task RefundAsync(string gatewayRef, string? gatewayTransactionId, decimal amount, string currency, CancellationToken cancellationToken = default) =>
        FailRefunds
            ? throw new PaymentGatewayException("Deliberately failing fake gateway (seeder).")
            : Task.CompletedTask;
}
