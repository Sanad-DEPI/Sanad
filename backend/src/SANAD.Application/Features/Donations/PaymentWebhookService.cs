using System.Security.Cryptography;
using System.Text;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;
using SANAD.Domain.Exceptions;

namespace SANAD.Application.Features.Donations;

public sealed class PaymentWebhookService : IPaymentWebhookService
{
    private readonly IDonationStore store;
    private readonly IReadOnlyList<IPaymentGateway> gateways;
    private readonly TimeProvider time;
    private readonly IBusinessNotificationPublisher? notifications;

    public PaymentWebhookService(IDonationStore store, IEnumerable<IPaymentGateway> gateways, TimeProvider time, IBusinessNotificationPublisher? notifications = null)
    {
        this.store = store;
        this.gateways = gateways.ToList();
        this.time = time;
        this.notifications = notifications;
    }

    public async Task<WebhookOutcome> HandleAsync(
        string payload,
        IReadOnlyDictionary<string, string> parameters,
        CancellationToken cancellationToken = default)
    {
        GatewayWebhookEvent? webhookEvent = null;
        foreach (var gw in gateways)
        {
            webhookEvent = gw.VerifyAndParseWebhook(payload, parameters);
            if (webhookEvent is not null)
            {
                break;
            }
        }

        if (webhookEvent is null)
        {
            return WebhookOutcome.InvalidSignature;
        }

        return await HandleVerifiedAsync(webhookEvent, payload, cancellationToken);
    }

    public async Task<WebhookOutcome> HandleVerifiedAsync(
        GatewayWebhookEvent webhookEvent,
        string payload,
        CancellationToken cancellationToken = default)
    {
        if (webhookEvent.Ignore)
        {
            return WebhookOutcome.Ignored;
        }

        var transaction = await store.GetTransactionByGatewayRefAsync(webhookEvent.GatewayRef, cancellationToken);
        if (transaction is null)
        {
            return WebhookOutcome.UnknownReference;
        }

        var donation = await store.GetDonationAsync(transaction.DonationId, cancellationToken);
        if (donation is null)
        {
            return WebhookOutcome.UnknownReference;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var payloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        var donationId = donation.Id;

        // The event row and the donation state change commit together under a serializable
        // transaction. The unique index on the event makes a concurrent duplicate lose the insert,
        // so the same event can never be applied twice.
        WebhookOutcome outcome;
        try
        {
            outcome = await store.InSerializableTransactionAsync(async () =>
            {
            var recorded = await store.TryRecordWebhookEventAsync(
                new PaymentWebhookEvent
                {
                    Id = Guid.NewGuid(),
                    Gateway = transaction.Gateway,
                    GatewayRef = transaction.GatewayRef,
                    PayloadHash = payloadHash,
                    ReceivedAt = now
                },
                cancellationToken);

            if (!recorded)
            {
                return WebhookOutcome.Duplicate;
            }

            var canApply = donation.Status == DonationStatus.Pending
                           || (donation.Status == DonationStatus.Failed && webhookEvent.Succeeded);
            if (!canApply)
            {
                return WebhookOutcome.Duplicate;
            }

            if (webhookEvent.Succeeded)
            {
                transaction.RecordWebhook("Succeeded", payloadHash, now, webhookEvent.GatewayTransactionId);
                donation.MarkSucceeded(now);
            }
            else
            {
                transaction.RecordWebhook("Failed", payloadHash, now, webhookEvent.GatewayTransactionId);
                donation.MarkFailed();
            }

            await store.SaveChangesAsync(cancellationToken);
            return WebhookOutcome.Processed;
        }, cancellationToken);
        }
        catch (ConcurrentOperationException)
        {
            // Another delivery changed the donation first. The event is not applied again.
            return WebhookOutcome.Duplicate;
        }

        if (outcome == WebhookOutcome.Processed && webhookEvent.Succeeded && notifications is not null)
        {
            // Best-effort: the payment is already committed, so a notification problem must not
            // change the webhook result. The publisher logs and swallows its own failures.
            await notifications.DonationSucceededAsync(donationId, cancellationToken);
        }

        return outcome;
    }
}
