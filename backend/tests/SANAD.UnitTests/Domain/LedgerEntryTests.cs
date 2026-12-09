using SANAD.Domain.Entities;
using SANAD.Domain.Enums;

namespace SANAD.UnitTests.Domain;

public class LedgerEntryTests
{
    private static readonly DateTime Now = new(2026, 11, 26, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(LedgerEntryType.Donation)]
    [InlineData(LedgerEntryType.Fee)]
    [InlineData(LedgerEntryType.Refund)]
    public void Create_WithDonationReference_Succeeds(LedgerEntryType type)
    {
        var id = Guid.NewGuid();
        var entry = LedgerEntry.Create(type, 100m, id, null, null, Now);
        Assert.Equal(id, entry.DonationId);
        Assert.Equal(type, entry.EntryType);
    }

    [Fact]
    public void Create_AllocationWithAllocationReference_Succeeds()
    {
        var entry = LedgerEntry.Create(LedgerEntryType.Allocation, 50m, null, Guid.NewGuid(), null, Now);
        Assert.NotNull(entry.AllocationId);
    }

    [Fact]
    public void Create_PayoutWithPayoutReference_Succeeds()
    {
        var entry = LedgerEntry.Create(LedgerEntryType.Payout, 50m, null, null, Guid.NewGuid(), Now);
        Assert.NotNull(entry.PayoutId);
    }

    [Fact]
    public void Create_WithNoReference_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            LedgerEntry.Create(LedgerEntryType.Donation, 1m, null, null, null, Now));
    }

    [Fact]
    public void Create_WithMoreThanOneReference_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            LedgerEntry.Create(LedgerEntryType.Donation, 1m, Guid.NewGuid(), Guid.NewGuid(), null, Now));
    }

    [Theory]
    [InlineData(LedgerEntryType.Allocation)]
    [InlineData(LedgerEntryType.Payout)]
    public void Create_WithMismatchedEntryType_Throws(LedgerEntryType type)
    {
        Assert.Throws<ArgumentException>(() =>
            LedgerEntry.Create(type, 1m, Guid.NewGuid(), null, null, Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveAmount_Throws(int amount)
    {
        Assert.Throws<ArgumentException>(() =>
            LedgerEntry.Create(LedgerEntryType.Donation, amount, Guid.NewGuid(), null, null, Now));
    }
}
