using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class DonorConfiguration : IEntityTypeConfiguration<Donor>
{
    public void Configure(EntityTypeBuilder<Donor> builder)
    {
        builder.ToTable("Donors", table => table.HasCheckConstraint(
            "CK_Donors_SoftDelete",
            "([IsDeleted] = 1 AND [DeletedAt] IS NOT NULL) OR ([IsDeleted] = 0 AND [DeletedAt] IS NULL)"));

        builder.HasKey(donor => donor.Id);
        builder.Property(donor => donor.Id).ValueGeneratedNever();

        builder.Property(donor => donor.UserId).IsRequired().HasMaxLength(450);
        builder.Property(donor => donor.PreferredChannel).HasConversion<string>().HasMaxLength(16);
        builder.Property(donor => donor.DeletedById).HasMaxLength(450);

        builder.HasIndex(donor => donor.UserId).IsUnique();

        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<Donor>(donor => donor.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(donor => donor.DeletedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
