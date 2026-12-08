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
        // ERD name: NOTIFICATIONOUTBOX.
        b.ToTable("NotificationOutbox", t =>
        {
            t.HasCheckConstraint("CK_NotificationOutbox_Type", $"[Type] IN ({SqlList(NotificationType.All)})");
            t.HasCheckConstraint("CK_NotificationOutbox_Channel", $"[Channel] IN ({SqlList(NotificationChannel.All)})");
            t.HasCheckConstraint("CK_NotificationOutbox_Status", $"[Status] IN ({SqlList(NotificationStatus.All)})");
            t.HasCheckConstraint("CK_NotificationOutbox_Attempts", "[Attempts] >= 0");
            t.HasCheckConstraint("CK_NotificationOutbox_TypeReferences", """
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
        b.Property(x => x.ReadAt).IsRequired(false);
        b.Property(x => x.FailureReason).IsRequired(false).HasMaxLength(1000);
        b.Property(x => x.LastAttemptAt).IsRequired(false);
        b.Property(x => x.NextAttemptAt).IsRequired(false);

        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).IsRequired().OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Case>().WithMany().HasForeignKey(x => x.CaseId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<SpecificNeed>().WithMany().HasForeignKey(x => x.SpecificNeedId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);

        // Delivery polling: due Queued rows. Inbox reads: one recipient, newest first.
        b.HasIndex(x => new { x.Status, x.NextAttemptAt });
        b.HasIndex(x => new { x.UserId, x.CreatedAt });
        b.HasIndex(x => new { x.UserId, x.ReadAt });
    }

    private static string SqlList(IEnumerable<string> values) => string.Join(", ", values.Select(x => $"'{x}'"));
}
