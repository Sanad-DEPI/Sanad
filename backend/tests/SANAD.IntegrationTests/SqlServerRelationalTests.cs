using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Identity;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

/// <summary>
/// One isolated LocalDB database per test class, created from the real migrations. The database name
/// contains a GUID, so no existing database is touched, and the fixture deletes only that database.
/// When LocalDB is not installed the tests skip instead of failing.
/// </summary>
public sealed class SqlServerTestDatabase : IAsyncLifetime
{
    public const string MasterConnection =
        @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=5";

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
    }

    public AppDbContext CreateContext()
    {
        var connectionString =
            $@"Server=(localdb)\MSSQLLocalDB;Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=5";

        return new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options);
    }
}

/// <summary>
/// Relational checks that EF Core InMemory cannot perform: filtered unique indexes, check
/// constraints, and transaction rollback on a real SQL Server schema built from the migrations.
/// </summary>
public sealed class SqlServerRelationalTests(SqlServerTestDatabase database)
    : IClassFixture<SqlServerTestDatabase>
{
    [Fact]
    public async Task Migrations_Apply_To_An_Empty_Database()
    {
        EnsureAvailable();

        await using var db = database.CreateContext();
        var applied = await db.Database.GetAppliedMigrationsAsync();

        Assert.NotEmpty(applied);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Guest_Donation_Check_Constraint_Rejects_A_Donor_And_Guest_Combination()
    {
        EnsureAvailable();

        await using var db = database.CreateContext();
        // The category name has a unique index, so reuse the row another test may have created.
        var category = await db.DonationCategories.FirstOrDefaultAsync(
            item => item.Name == DonationCategoryNames.Health);
        if (category is null)
        {
            category = DonationCategory.Create(DonationCategoryNames.Health);
            db.DonationCategories.Add(category);
            await db.SaveChangesAsync();
        }

        var exception = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO [Donations]
                ([Id], [DonorId], [CategoryId], [GuestReceiptEmail], [GuestReceiptToken],
                 [Amount], [FeeAmount], [Currency], [Status], [CreatedAt], [ConfirmedAt])
            VALUES
                (@id, NULL, @categoryId, NULL, NULL, 100, 0, 'EGP', 'Pending', SYSUTCDATETIME(), NULL)
            """,
            new SqlParameter("@id", Guid.NewGuid()),
            new SqlParameter("@categoryId", category.Id)));

        Assert.Contains("CK_Donations_GuestOrDonor", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Guest_Donation_Stores_Without_A_Donor_Or_Category()
    {
        EnsureAvailable();

        await using var db = database.CreateContext();
        var email = $"guest-{Guid.NewGuid():N}@example.test";
        var donation = Donation.CreateGuest(
            email,
            Guid.NewGuid().ToString("N"),
            250m,
            0m,
            "EGP",
            DateTime.UtcNow);

        db.Donations.Add(donation);
        await db.SaveChangesAsync();

        await using var verify = database.CreateContext();
        var saved = await verify.Donations.SingleAsync(item => item.Id == donation.Id);
        Assert.Null(saved.DonorId);
        Assert.Null(saved.CategoryId);
        Assert.Equal(email, saved.GuestReceiptEmail);
    }

    [Fact]
    public async Task One_Active_Case_Per_Family_Is_Enforced_By_The_Filtered_Index()
    {
        EnsureAvailable();

        await using var db = database.CreateContext();
        var user = await AddUserAsync(db);
        var family = await AddFamilyAsync(db, user.Id);

        db.Cases.Add(new Case
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            CreatedByUserId = user.Id,
            Status = CaseStatus.Verified
        });
        await db.SaveChangesAsync();

        db.Cases.Add(new Case
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            CreatedByUserId = user.Id,
            Status = CaseStatus.PendingReview
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains(
            "IX_Cases_FamilyId_ActiveUnique",
            exception.InnerException?.Message ?? exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_Closed_Case_Does_Not_Block_A_New_Active_Case()
    {
        EnsureAvailable();

        await using var db = database.CreateContext();
        var user = await AddUserAsync(db);
        var family = await AddFamilyAsync(db, user.Id);

        db.Cases.Add(new Case
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            CreatedByUserId = user.Id,
            Status = CaseStatus.Closed
        });
        db.Cases.Add(new Case
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            CreatedByUserId = user.Id,
            Status = CaseStatus.Verified
        });

        await db.SaveChangesAsync();

        Assert.Equal(2, await db.Cases.CountAsync(item => item.FamilyId == family.Id));
    }

    [Fact]
    public async Task Duplicate_Webhook_Event_Is_Rejected_By_The_Unique_Index()
    {
        EnsureAvailable();

        var gatewayRef = $"ref-{Guid.NewGuid():N}";
        await using var db = database.CreateContext();

        db.PaymentWebhookEvents.Add(new PaymentWebhookEvent
        {
            Id = Guid.NewGuid(),
            Gateway = "Fake",
            GatewayRef = gatewayRef,
            PayloadHash = "hash-1",
            ReceivedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        db.PaymentWebhookEvents.Add(new PaymentWebhookEvent
        {
            Id = Guid.NewGuid(),
            Gateway = "Fake",
            GatewayRef = gatewayRef,
            PayloadHash = "hash-1",
            ReceivedAt = DateTime.UtcNow
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task A_Failed_Serializable_Transaction_Rolls_Back_The_Donation()
    {
        EnsureAvailable();

        await using var db = database.CreateContext();
        var email = $"rollback-{Guid.NewGuid():N}@example.test";

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            db.ExecuteInSerializableTransactionAsync<object>(async () =>
            {
                db.Donations.Add(Donation.CreateGuest(
                    email,
                    Guid.NewGuid().ToString("N"),
                    100m,
                    0m,
                    "EGP",
                    DateTime.UtcNow));
                await db.SaveChangesAsync();
                throw new InvalidOperationException("Simulated failure after the insert.");
            }));

        await using var verify = database.CreateContext();
        Assert.False(await verify.Donations.AnyAsync(item => item.GuestReceiptEmail == email));
    }

    private void EnsureAvailable()
    {
        if (!database.IsAvailable)
        {
            throw Xunit.Sdk.SkipException.ForSkip(
                $"LocalDB is not available: {database.UnavailableReason}");
        }
    }

    private static async Task<ApplicationUser> AddUserAsync(AppDbContext db)
    {
        var email = $"relational-{Guid.NewGuid():N}@example.test";
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString()
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<Family> AddFamilyAsync(AppDbContext db, string userId)
    {
        var family = new Family
        {
            Id = Guid.NewGuid(),
            PrimaryBeneficiaryUserId = userId,
            HeadFullNameEnc = "encrypted-name",
            AddressEnc = "encrypted-address",
            PhoneEnc = "encrypted-phone",
            Governorate = "Cairo",
            CreatedAt = DateTime.UtcNow
        };

        db.Families.Add(family);
        await db.SaveChangesAsync();
        return family;
    }
}
