using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class SpecificNeedPurchaseSourceConfiguration : IEntityTypeConfiguration<SpecificNeedPurchaseSource>
{
    public void Configure(EntityTypeBuilder<SpecificNeedPurchaseSource> builder)
    {
        builder.ToTable("SpecificNeedPurchaseSources");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();

        builder.HasOne<SpecificNeedPurchase>()
            .WithMany(purchase => purchase.Sources)
            .HasForeignKey(item => item.PurchaseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DonationAllocation>()
            .WithMany()
            .HasForeignKey(item => item.AllocationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(item => new { item.PurchaseId, item.AllocationId }).IsUnique();
        builder.HasIndex(item => item.AllocationId);
    }
}
