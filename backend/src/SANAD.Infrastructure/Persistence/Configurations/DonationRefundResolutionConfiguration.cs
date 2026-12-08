using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class DonationRefundResolutionConfiguration : IEntityTypeConfiguration<DonationRefundResolution>
{
    public void Configure(EntityTypeBuilder<DonationRefundResolution> builder)
    {
        builder.ToTable("DonationRefundResolutions");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.ActorId).HasMaxLength(450).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(item => item.ResolvedAt).IsRequired();

        builder.HasOne<Donation>()
            .WithMany()
            .HasForeignKey(item => item.DonationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(item => item.ActorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.DonationId, item.ResolvedAt });
    }
}
