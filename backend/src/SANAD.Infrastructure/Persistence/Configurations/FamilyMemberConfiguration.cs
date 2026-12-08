using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class FamilyMemberConfiguration : IEntityTypeConfiguration<FamilyMember>
{
    public void Configure(EntityTypeBuilder<FamilyMember> builder)
    {
        builder.ToTable("FamilyMembers", t =>
        {
            t.HasCheckConstraint(
                "CK_FamilyMembers_SoftDelete",
                "([IsDeleted] = 1 AND [DeletedAt] IS NOT NULL) OR ([IsDeleted] = 0 AND [DeletedAt] IS NULL)");
        });

        builder.HasKey(m => m.Id);

        builder.Property(m => m.FamilyId)
            .IsRequired();

        builder.HasIndex(m => m.FamilyId);

        builder.Property(m => m.FullNameEnc)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(m => m.NationalIdEnc)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(m => m.NationalIdHash)
            .IsRequired(false)
            .HasMaxLength(128);

        builder.HasIndex(m => m.NationalIdHash)
            .IsUnique()
            .HasFilter("[NationalIdHash] IS NOT NULL");

        builder.Property(m => m.IsHouseholdHead)
            .IsRequired()
            .HasDefaultValue(false);
        builder.HasIndex(m => m.FamilyId)
            .IsUnique()
            .HasFilter("[IsHouseholdHead] = 1");

        builder.Property(m => m.BirthDate)
            .IsRequired();

        builder.Property(m => m.Gender)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(m => m.Relation)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(m => m.IsProvider)
            .IsRequired();

        builder.Property(m => m.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(m => m.DeletedAt)
            .IsRequired(false);

        builder.Property(m => m.DeletedById)
            .IsRequired(false)
            .HasMaxLength(450);

        // Foreign key to Identity ApplicationUser for DeletedById
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(m => m.DeletedById)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Global query filter for soft delete
        builder.HasQueryFilter(m => !m.IsDeleted);
    }
}
