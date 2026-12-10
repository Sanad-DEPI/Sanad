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
    private static readonly Guid FoodId = new("a1b2c3d4-0004-4000-8000-000000000004");
    private static readonly Guid ClothingId = new("a1b2c3d4-0005-4000-8000-000000000005");
    private static readonly Guid HousingId = new("a1b2c3d4-0006-4000-8000-000000000006");
    private static readonly Guid EmergencyReliefId = new("a1b2c3d4-0007-4000-8000-000000000007");
    private static readonly Guid OrphanSupportId = new("a1b2c3d4-0008-4000-8000-000000000008");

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
            new { Id = HealthId, Name = DonationCategoryNames.Health, IsActive = true },
            new { Id = FoodId, Name = DonationCategoryNames.Food, IsActive = true },
            new { Id = ClothingId, Name = DonationCategoryNames.Clothing, IsActive = true },
            new { Id = HousingId, Name = DonationCategoryNames.Housing, IsActive = true },
            new { Id = EmergencyReliefId, Name = DonationCategoryNames.EmergencyRelief, IsActive = true },
            new { Id = OrphanSupportId, Name = DonationCategoryNames.OrphanSupport, IsActive = true });
    }
}
