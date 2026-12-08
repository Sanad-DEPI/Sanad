using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable("NotificationPreferences");
        builder.HasKey(preference => new { preference.UserId, preference.Type });
        builder.Property(preference => preference.UserId).HasMaxLength(450);
        builder.Property(preference => preference.Type).HasMaxLength(50);
        builder.Property(preference => preference.EmailEnabled).IsRequired();
        builder.Property(preference => preference.UpdatedAt).IsRequired();
    }
}
