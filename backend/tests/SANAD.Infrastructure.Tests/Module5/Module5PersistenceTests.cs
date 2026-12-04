// Requires Microsoft.EntityFrameworkCore.InMemory. Not compiled or run when written (NuGet was unreachable).
using Microsoft.EntityFrameworkCore;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Persistence.Configurations;
using SANAD.Infrastructure.Services;
using Xunit;

namespace SANAD.Infrastructure.Tests.Module5;

public sealed class Module5PersistenceTests
{
    private sealed class TestContext(DbContextOptions<TestContext> options) : DbContext(options)
    {
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<Report> Reports => Set<Report>();
        protected override void OnModelCreating(ModelBuilder builder) => builder.ApplyConfiguration(new ReportConfiguration());
    }

    private static TestContext Create() => new(new DbContextOptionsBuilder<TestContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .AddInterceptors(new AuditLogAppendOnlyInterceptor())
        .Options);

    private static AuditLog Entry() => new() { Id = Guid.NewGuid(), UserId = "u1", Action = "A", EntityName = "E", EntityId = "1", At = DateTime.UtcNow };

    [Fact]
    public async Task AuditLog_CannotBeModified()
    {
        await using var db = Create();
        var entry = Entry();
        db.Add(entry);
        await db.SaveChangesAsync();
        entry.Action = "B";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task AuditLog_CannotBeDeleted()
    {
        await using var db = Create();
        var entry = Entry();
        db.Add(entry);
        await db.SaveChangesAsync();
        db.Remove(entry);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task SoftDeletedReport_IsHiddenButKept()
    {
        await using var db = Create();
        db.Add(new Report { Id = Guid.NewGuid(), GeneratedById = "u1", ReportType = "T", PeriodStart = new(2026, 1, 1), PeriodEnd = new(2026, 1, 31),
            FilePath = "p", FileHash = "h", CreatedAt = DateTime.UtcNow, IsDeleted = true, DeletedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        Assert.Empty(await db.Reports.ToListAsync());
        Assert.Single(await db.Reports.IgnoreQueryFilters().ToListAsync());
    }
}
