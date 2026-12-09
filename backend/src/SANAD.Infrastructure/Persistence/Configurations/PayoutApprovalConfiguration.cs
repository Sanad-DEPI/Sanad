using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class PayoutApprovalConfiguration : IEntityTypeConfiguration<PayoutApproval>
{
    public void Configure(EntityTypeBuilder<PayoutApproval> builder)
    {
        builder.ToTable("PayoutApprovals");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Step).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(1000);
        builder.Property(x => x.DecidedAt).IsRequired();

        // 450 matches the Identity user key length.
        builder.Property(x => x.ActorId).HasMaxLength(450).IsRequired();

        builder.HasIndex(x => x.PayoutId);
        builder.HasIndex(x => x.ActorId);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.ActorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
