using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SANAD.Domain.Entities;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Persistence;
using SANAD.Infrastructure.Persistence.Configurations;

namespace SANAD.IntegrationTests;

public class PayoutModelConfigurationTests
{
    private static readonly Type[] ModuleTypes =
    [
        typeof(DonationAllocation),
        typeof(LedgerEntry),
        typeof(Payout),
        typeof(PayoutApproval)
    ];

    private static AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    // The runtime model drops check constraints and value-conversion settings,
    // so the design-time model is the one that reflects the configuration we wrote.
    private static IModel GetModel(AppDbContext context) =>
        context.GetService<IDesignTimeModel>().Model;

    [Fact]
    public void MoneyColumns_UseDecimal18Scale2()
    {
        using var context = CreateContext();
        var model = GetModel(context);

        foreach (var type in new[] { typeof(DonationAllocation), typeof(LedgerEntry), typeof(Payout) })
        {
            var amount = model.FindEntityType(type)!.FindProperty("Amount")!;
            Assert.Equal(18, amount.GetPrecision());
            Assert.Equal(2, amount.GetScale());
        }
    }

    [Fact]
    public void FinancialRecords_NeverCascadeDelete()
    {
        using var context = CreateContext();
        var model = GetModel(context);

        foreach (var type in ModuleTypes)
        {
            foreach (var foreignKey in model.FindEntityType(type)!.GetForeignKeys())
            {
                Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
            }
        }
    }

    [Theory]
    [InlineData(typeof(Payout), "Status")]
    [InlineData(typeof(Payout), "Method")]
    [InlineData(typeof(LedgerEntry), "EntryType")]
    [InlineData(typeof(PayoutApproval), "Step")]
    [InlineData(typeof(PayoutApproval), "Decision")]
    public void Enums_AreStoredAsStrings(Type entity, string property)
    {
        using var context = CreateContext();

        var column = GetModel(context).FindEntityType(entity)!.FindProperty(property)!;

        Assert.Equal(typeof(string), column.GetProviderClrType());
    }

    [Fact]
    public void LedgerEntry_HasExactlyOneReferenceCheckConstraint()
    {
        using var context = CreateContext();

        var constraints = GetModel(context).FindEntityType(typeof(LedgerEntry))!.GetCheckConstraints();

        Assert.Contains(constraints, c => c.Name == LedgerEntryConfiguration.ExactlyOneReferenceConstraint);
    }

    [Fact]
    public void Payout_UsesAConcurrencyToken()
    {
        using var context = CreateContext();

        var stamp = GetModel(context).FindEntityType(typeof(Payout))!.FindProperty("ConcurrencyStamp")!;

        Assert.True(stamp.IsConcurrencyToken);
    }

    [Theory]
    [InlineData(typeof(Payout))]
    [InlineData(typeof(DonationAllocation))]
    public void PayoutAndAllocation_AreLinkedToTheirCase(Type entity)
    {
        using var context = CreateContext();

        var foreignKeys = GetModel(context).FindEntityType(entity)!.GetForeignKeys();

        Assert.Contains(foreignKeys, key => key.PrincipalEntityType.ClrType == typeof(Case));
    }

    [Fact]
    public void Allocation_IsLinkedToItsSpecificNeed()
    {
        using var context = CreateContext();

        var foreignKeys = GetModel(context).FindEntityType(typeof(DonationAllocation))!.GetForeignKeys();

        Assert.Contains(foreignKeys, key => key.PrincipalEntityType.ClrType == typeof(SpecificNeed));
    }

    [Theory]
    [InlineData(typeof(LedgerEntry))]
    [InlineData(typeof(DonationAllocation))]
    public void LedgerAndAllocation_AreLinkedToTheirDonation(Type entity)
    {
        using var context = CreateContext();

        var foreignKeys = GetModel(context).FindEntityType(entity)!.GetForeignKeys();

        Assert.Contains(foreignKeys, key => key.PrincipalEntityType.ClrType == typeof(Donation));
    }
}
