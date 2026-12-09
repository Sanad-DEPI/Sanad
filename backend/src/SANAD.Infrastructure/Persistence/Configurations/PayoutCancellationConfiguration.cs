using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class PayoutCancellationConfiguration : IEntityTypeConfiguration<PayoutCancellation>
{
    public void Configure(EntityTypeBuilder<PayoutCancellation> builder)
    {
        builder.ToTable("PayoutCancellations");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.ActorId).HasMaxLength(450).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(item => item.CancelledAt).IsRequired();
        builder.HasOne<Payout>()
            .WithMany()
            .HasForeignKey(item => item.PayoutId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(item => item.ActorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => item.PayoutId).IsUnique();
    }
}
