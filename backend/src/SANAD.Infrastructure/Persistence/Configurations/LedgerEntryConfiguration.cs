using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;
using SANAD.Domain.Models;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public const string ExactlyOneReferenceConstraint = "CK_LedgerEntries_ExactlyOneReference";

    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("LedgerEntries", table =>
        {
            // DR-16: exactly one reference is set, and it matches EntryType.
            table.HasCheckConstraint(
                ExactlyOneReferenceConstraint,
                "(CASE WHEN [DonationId] IS NOT NULL THEN 1 ELSE 0 END" +
                " + CASE WHEN [AllocationId] IS NOT NULL THEN 1 ELSE 0 END" +
                " + CASE WHEN [PayoutId] IS NOT NULL THEN 1 ELSE 0 END) = 1" +
                " AND (([EntryType] IN ('Donation', 'Fee', 'Refund') AND [DonationId] IS NOT NULL)" +
                " OR ([EntryType] = 'Allocation' AND [AllocationId] IS NOT NULL)" +
                " OR ([EntryType] = 'Payout' AND [PayoutId] IS NOT NULL))");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.EntryType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasIndex(x => x.DonationId);
        builder.HasIndex(x => x.AllocationId);
        builder.HasIndex(x => x.PayoutId);

        builder.HasOne<Donation>()
            .WithMany()
            .HasForeignKey(x => x.DonationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DonationAllocation>()
            .WithMany()
            .HasForeignKey(x => x.AllocationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Payout>()
            .WithMany()
            .HasForeignKey(x => x.PayoutId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
