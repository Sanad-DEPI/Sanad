using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class PayoutAllocationSourceConfiguration : IEntityTypeConfiguration<PayoutAllocationSource>
{
    public void Configure(EntityTypeBuilder<PayoutAllocationSource> builder)
    {
        builder.ToTable("PayoutAllocationSources");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();

        builder.HasOne<Payout>()
            .WithMany(payout => payout.AllocationSources)
            .HasForeignKey(item => item.PayoutId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DonationAllocation>()
            .WithMany()
            .HasForeignKey(item => item.AllocationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(item => new { item.PayoutId, item.AllocationId }).IsUnique();
        builder.HasIndex(item => item.AllocationId);
    }
}
