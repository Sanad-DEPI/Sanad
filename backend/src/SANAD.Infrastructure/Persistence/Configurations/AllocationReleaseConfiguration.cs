using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class AllocationReleaseConfiguration : IEntityTypeConfiguration<AllocationRelease>
{
    public void Configure(EntityTypeBuilder<AllocationRelease> builder)
    {
        builder.ToTable("AllocationReleases");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Reason).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(item => item.ReferenceId).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.ReleasedAt).IsRequired();

        builder.HasOne<DonationAllocation>()
            .WithMany()
            .HasForeignKey(item => item.AllocationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.AllocationId, item.Reason, item.ReferenceId }).IsUnique();
    }
}
