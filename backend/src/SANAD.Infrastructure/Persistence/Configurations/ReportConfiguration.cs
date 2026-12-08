using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> b)
    {
        b.ToTable("Reports", t =>
        {
            t.HasCheckConstraint("CK_Reports_SoftDelete", "([IsDeleted] = 1 AND [DeletedAt] IS NOT NULL) OR ([IsDeleted] = 0 AND [DeletedAt] IS NULL)");
            t.HasCheckConstraint("CK_Reports_Period", "[PeriodEnd] >= [PeriodStart]");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.GeneratedById).IsRequired().HasMaxLength(450);
        b.Property(x => x.ReportType).IsRequired().HasMaxLength(100);
        b.Property(x => x.PeriodStart).HasColumnType("date").IsRequired();
        b.Property(x => x.PeriodEnd).HasColumnType("date").IsRequired();
        b.Property(x => x.FilePath).IsRequired().HasMaxLength(500);
        b.Property(x => x.FileHash).IsRequired().HasMaxLength(128);
        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        b.Property(x => x.DeletedAt).IsRequired(false);
        b.Property(x => x.DeletedById).IsRequired(false).HasMaxLength(450);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.GeneratedById).IsRequired().OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DeletedById).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ReportType, x.CreatedAt });
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}
