using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class NotificationOutboxConfiguration : IEntityTypeConfiguration<NotificationOutbox>
{
    public void Configure(EntityTypeBuilder<NotificationOutbox> b)
    {
        b.ToTable("NotificationOutboxes", t =>
        {
            t.HasCheckConstraint("CK_NotificationOutboxes_Type", $"[Type] IN ({SqlList(NotificationType.All)})");
            t.HasCheckConstraint("CK_NotificationOutboxes_Channel", $"[Channel] IN ({SqlList(NotificationChannel.All)})");
            t.HasCheckConstraint("CK_NotificationOutboxes_Status", $"[Status] IN ({SqlList(NotificationStatus.All)})");
            t.HasCheckConstraint("CK_NotificationOutboxes_Attempts", "[Attempts] >= 0");
            t.HasCheckConstraint("CK_NotificationOutboxes_TypeReferences", """
                ([Type] = 'DonationImpact' AND [DonationId] IS NOT NULL AND [PayoutId] IS NULL AND [CaseId] IS NULL AND [SpecificNeedId] IS NULL) OR
                ([Type] = 'PayoutImpact' AND [PayoutId] IS NOT NULL AND [DonationId] IS NULL AND [CaseId] IS NULL AND [SpecificNeedId] IS NULL) OR
                ([Type] = 'CaseStatus' AND [CaseId] IS NOT NULL AND [DonationId] IS NULL AND [PayoutId] IS NULL AND [SpecificNeedId] IS NULL) OR
                ([Type] = 'SpecificNeedCovered' AND [SpecificNeedId] IS NOT NULL AND [DonationId] IS NULL AND [PayoutId] IS NULL AND [CaseId] IS NULL) OR
                ([Type] = 'MonthlyReminder' AND [DonationId] IS NULL AND [PayoutId] IS NULL AND [CaseId] IS NULL AND [SpecificNeedId] IS NULL)
                """);
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        b.Property(x => x.Type).IsRequired().HasMaxLength(50);
        b.Property(x => x.Channel).IsRequired().HasMaxLength(20);
        b.Property(x => x.Subject).IsRequired().HasMaxLength(250);
        b.Property(x => x.Body).IsRequired().HasMaxLength(4000);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20).HasDefaultValue(NotificationStatus.Queued);
        b.Property(x => x.Attempts).IsRequired().HasDefaultValue(0);
        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.SentAt).IsRequired(false);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).IsRequired().OnDelete(DeleteBehavior.Restrict);
        // ERD references to entities that exist today. DonationId and PayoutId get their FKs
        // when Modules 3 and 4 add DONATION and PAYOUT.
        b.HasOne<Case>().WithMany().HasForeignKey(x => x.CaseId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<SpecificNeed>().WithMany().HasForeignKey(x => x.SpecificNeedId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.Status, x.CreatedAt });
        b.HasIndex(x => x.UserId);
    }

    private static string SqlList(IEnumerable<string> values) => string.Join(", ", values.Select(x => $"'{x}'"));
}
