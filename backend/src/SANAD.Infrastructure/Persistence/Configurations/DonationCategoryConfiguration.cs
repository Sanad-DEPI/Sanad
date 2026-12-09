using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Constants;
using SANAD.Domain.Models;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class DonationCategoryConfiguration : IEntityTypeConfiguration<DonationCategory>
{
    private static readonly Guid GeneralId = new("a1b2c3d4-0001-4000-8000-000000000001");
    private static readonly Guid EducationId = new("a1b2c3d4-0002-4000-8000-000000000002");
    private static readonly Guid HealthId = new("a1b2c3d4-0003-4000-8000-000000000003");

    public void Configure(EntityTypeBuilder<DonationCategory> builder)
    {
        builder.ToTable("DonationCategories");

        builder.HasKey(category => category.Id);
        builder.Property(category => category.Id).ValueGeneratedNever();

        builder.Property(category => category.Name).IsRequired().HasMaxLength(50);
        builder.HasIndex(category => category.Name).IsUnique();

        builder.HasData(
            new { Id = GeneralId, Name = DonationCategoryNames.General, IsActive = true },
            new { Id = EducationId, Name = DonationCategoryNames.Education, IsActive = true },
            new { Id = HealthId, Name = DonationCategoryNames.Health, IsActive = true });
    }
}
