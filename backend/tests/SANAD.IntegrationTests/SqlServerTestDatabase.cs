using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public sealed class SqlServerTestDatabase : IAsyncLifetime
{
    public const string ConnectionVariable = "SANAD_TEST_SQLSERVER";

    private const string LocalDbMaster =
        @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=5";

    public string MasterConnection { get; } =
        Environment.GetEnvironmentVariable(ConnectionVariable) is { Length: > 0 } configured
            ? new SqlConnectionStringBuilder(configured) { InitialCatalog = "master", ConnectTimeout = 5 }.ConnectionString
            : LocalDbMaster;

    public string DatabaseName { get; } = $"SanadRelationalTests_{Guid.NewGuid():N}";

    public bool IsAvailable { get; private set; }

    public string UnavailableReason { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        try
        {
            await using var connection = new SqlConnection(MasterConnection);
            await connection.OpenAsync();
        }
        catch (Exception exception)
        {
            UnavailableReason = exception.Message;
            return;
        }

        await using (var db = CreateContext())
        {
            await db.Database.MigrateAsync();
        }

        IsAvailable = true;
    }

    public async Task DisposeAsync()
    {
        if (!IsAvailable)
        {
            return;
        }

        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
        SqlConnection.ClearAllPools();
    }

    public AppDbContext CreateContext()
    {
        var connectionString = new SqlConnectionStringBuilder(MasterConnection)
        {
            InitialCatalog = DatabaseName
        }.ConnectionString;

        return new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options);
    }
}
