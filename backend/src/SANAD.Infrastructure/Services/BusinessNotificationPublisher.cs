using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using SANAD.Infrastructure.Persistence;

namespace SANAD.Infrastructure.Services;

/// <summary>
/// Observes committed business events and writes notification-outbox rows for the affected user.
/// It reads only the identifiers and status it needs, resolves the recipient from the owning
/// module's data, and never changes business state. Notification problems are logged and never
/// fail the business operation that already committed.
/// </summary>
public sealed class BusinessNotificationPublisher(
    INotificationOutboxService notifications,
    AppDbContext db,
    TimeProvider clock,
    ILogger<BusinessNotificationPublisher> logger) : IBusinessNotificationPublisher
{
    private static readonly Dictionary<string, string> CaseStatusLabels = new(StringComparer.Ordinal)
    {
        [CaseStatus.Draft] = "مسودة",
        [CaseStatus.PendingReview] = "بانتظار المراجعة",
        [CaseStatus.Verified] = "موثّقة",
        [CaseStatus.Rejected] = "مرفوضة",
        [CaseStatus.Paused] = "موقوفة",
        [CaseStatus.Withdrawn] = "مسحوبة",
        [CaseStatus.Closed] = "مغلقة"
    };

    public Task CaseStatusChangedAsync(Guid caseId, string status, CancellationToken cancellationToken = default) =>
        PublishSafelyAsync(async () =>
        {
            var recipient = await CaseBeneficiaryAsync(caseId, cancellationToken);
            if (recipient is null)
            {
                return;
            }

            var label = CaseStatusLabels.TryGetValue(status, out var translated) ? translated : status;
            await EnqueueAsync(new EnqueueNotificationRequest
            {
                UserId = recipient,
                Type = NotificationType.CaseStatus,
                Channel = NotificationChannel.Email,
                Subject = "تحديث حالة الطلب",
                Body = $"تم تحديث حالة طلبك إلى: {label}.",
                CaseId = caseId
            }, cancellationToken);
        }, nameof(CaseStatusChangedAsync), cancellationToken);

    public Task DonationSucceededAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        PublishSafelyAsync(async () =>
        {
            var donorUserId = await db.Donations
                .AsNoTracking()
                .Where(donation => donation.Id == donationId)
                .Select(donation => new { DonorId = (Guid?)donation.DonorId })
                .FirstOrDefaultAsync(cancellationToken);

            if (donorUserId?.DonorId is null)
            {
                // Guest donations have no account, so there is no inbox to write to.
                return;
            }

            var recipient = await db.Donors
                .AsNoTracking()
                .Where(donor => donor.Id == donorUserId.DonorId.Value)
                .Select(donor => donor.UserId)
                .FirstOrDefaultAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(recipient))
            {
                return;
            }

            await EnqueueAsync(new EnqueueNotificationRequest
            {
                UserId = recipient,
                Type = NotificationType.DonationImpact,
                Channel = NotificationChannel.Email,
                Subject = "تم تأكيد تبرعك",
                Body = "تم استلام تبرعك وتأكيده بنجاح. شكرًا لمساهمتك.",
                DonationId = donationId
            }, cancellationToken);
        }, nameof(DonationSucceededAsync), cancellationToken);

    public Task PayoutExecutedAsync(Guid payoutId, CancellationToken cancellationToken = default) =>
        PublishSafelyAsync(async () =>
        {
            var caseId = await db.Payouts
                .AsNoTracking()
                .Where(payout => payout.Id == payoutId)
                .Select(payout => (Guid?)payout.CaseId)
                .FirstOrDefaultAsync(cancellationToken);

            if (caseId is null)
            {
                return;
            }

            var recipient = await CaseBeneficiaryAsync(caseId.Value, cancellationToken);
            if (recipient is null)
            {
                return;
            }

            await EnqueueAsync(new EnqueueNotificationRequest
            {
                UserId = recipient,
                Type = NotificationType.PayoutImpact,
                Channel = NotificationChannel.Email,
                Subject = "تنفيذ عملية صرف",
                Body = "تم تنفيذ عملية صرف مرتبطة بحالتك.",
                PayoutId = payoutId
            }, cancellationToken);
        }, nameof(PayoutExecutedAsync), cancellationToken);

    public Task NeedsFundedAsync(IReadOnlyCollection<Guid> needIds, CancellationToken cancellationToken = default) =>
        PublishSafelyAsync(async () =>
        {
            foreach (var needId in needIds.Distinct())
            {
                var caseId = await db.Set<SANAD.Domain.Entities.SpecificNeed>()
                    .AsNoTracking()
                    .Where(need => need.Id == needId)
                    .Select(need => (Guid?)need.CaseId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (caseId is null)
                {
                    continue;
                }

                var recipient = await CaseBeneficiaryAsync(caseId.Value, cancellationToken);
                if (recipient is null)
                {
                    continue;
                }

                await EnqueueAsync(new EnqueueNotificationRequest
                {
                    UserId = recipient,
                    Type = NotificationType.SpecificNeedCovered,
                    Channel = NotificationChannel.Email,
                    Subject = "تغطية احتياج",
                    Body = "تمت تغطية أحد احتياجات حالتك.",
                    SpecificNeedId = needId
                }, cancellationToken);
            }
        }, nameof(NeedsFundedAsync), cancellationToken);

    private async Task<string?> CaseBeneficiaryAsync(Guid caseId, CancellationToken cancellationToken)
    {
        var familyId = await db.Cases
            .AsNoTracking()
            .Where(caseEntity => caseEntity.Id == caseId)
            .Select(caseEntity => (Guid?)caseEntity.FamilyId)
            .FirstOrDefaultAsync(cancellationToken);

        if (familyId is null)
        {
            return null;
        }

        var userId = await db.Families
            .AsNoTracking()
            .Where(family => family.Id == familyId.Value)
            .Select(family => family.PrimaryBeneficiaryUserId)
            .FirstOrDefaultAsync(cancellationToken);

        return string.IsNullOrWhiteSpace(userId) ? null : userId;
    }

    private async Task EnqueueAsync(EnqueueNotificationRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Body))
        {
            return;
        }

        // FR-NOT-8: an email opt-out for this type keeps the in-app copy and stops email delivery.
        var emailOptedOut = await db.NotificationPreferences
            .AsNoTracking()
            .AnyAsync(preference =>
                    preference.UserId == request.UserId &&
                    preference.Type == request.Type &&
                    !preference.EmailEnabled,
                cancellationToken);

        request.Channel = emailOptedOut ? NotificationChannel.InApp : NotificationChannel.Email;
        await notifications.EnqueueAsync(request, cancellationToken);
    }

    private async Task PublishSafelyAsync(Func<Task> publish, string operation, CancellationToken cancellationToken)
    {
        try
        {
            await publish();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            // The business event has already committed. A notification failure must never turn a
            // successful financial or case operation into an error for the caller.
            logger.LogError(exception, "Publishing notification for {Operation} failed.", operation);
        }
    }
}
