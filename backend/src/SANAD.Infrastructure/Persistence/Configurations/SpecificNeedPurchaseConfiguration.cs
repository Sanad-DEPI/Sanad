using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class SpecificNeedPurchaseConfiguration : IEntityTypeConfiguration<SpecificNeedPurchase>
{
    public void Configure(EntityTypeBuilder<SpecificNeedPurchase> builder)
    {
        builder.ToTable("SpecificNeedPurchases", table =>
            table.HasCheckConstraint(
                "CK_SpecificNeedPurchases_Status",
                "[Status] IN ('Requested', 'Purchased', 'Cancelled')"));

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(item => item.RequestedById).HasMaxLength(450).IsRequired();
        builder.Property(item => item.RequestedAt).IsRequired();
        builder.Property(item => item.PurchasedById).HasMaxLength(450);
        builder.Property(item => item.PurchasedAt);
        builder.Property(item => item.Reference).HasMaxLength(100);

        builder.HasOne<Case>()
            .WithMany()
            .HasForeignKey(item => item.CaseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SpecificNeed>()
            .WithMany()
            .HasForeignKey(item => item.NeedId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.CaseId, item.NeedId });
    }
}
