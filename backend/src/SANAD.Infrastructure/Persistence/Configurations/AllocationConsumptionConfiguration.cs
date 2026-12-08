using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class AllocationConsumptionConfiguration : IEntityTypeConfiguration<AllocationConsumption>
{
    public void Configure(EntityTypeBuilder<AllocationConsumption> builder)
    {
        builder.ToTable("AllocationConsumptions", table =>
            table.HasCheckConstraint(
                "CK_AllocationConsumptions_Target",
                "([Type] = 'Payout' AND [PayoutId] IS NOT NULL AND [SpecificNeedPurchaseId] IS NULL)" +
                " OR ([Type] = 'SpecificNeedPurchase' AND [SpecificNeedPurchaseId] IS NOT NULL AND [PayoutId] IS NULL)"));

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.ConsumedAt).IsRequired();

        builder.HasOne<DonationAllocation>()
            .WithMany()
            .HasForeignKey(item => item.AllocationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Payout>()
            .WithMany()
            .HasForeignKey(item => item.PayoutId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SpecificNeedPurchase>()
            .WithMany()
            .HasForeignKey(item => item.SpecificNeedPurchaseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(item => new { item.PayoutId, item.AllocationId }).IsUnique()
            .HasFilter("[PayoutId] IS NOT NULL");
        builder.HasIndex(item => new { item.SpecificNeedPurchaseId, item.AllocationId }).IsUnique()
            .HasFilter("[SpecificNeedPurchaseId] IS NOT NULL");
        builder.HasIndex(item => item.AllocationId);
    }
}
