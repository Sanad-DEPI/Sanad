using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Services;

public sealed class NotificationOutboxWorkerOptions
{
    public const string SectionName = "Notifications:OutboxWorker";

    public int PollIntervalSeconds { get; init; } = 15;
    public int BatchSize { get; init; } = 25;

    /// <summary>Delivery attempts before a notification is marked Failed.</summary>
    public int MaxAttempts { get; init; } = 5;

    /// <summary>First retry delay; doubled for every later attempt.</summary>
    public int BaseBackoffSeconds { get; init; } = 30;

    /// <summary>Upper bound for the computed backoff.</summary>
    public int MaxBackoffSeconds { get; init; } = 3600;

    /// <summary>How long a claimed notification is reserved for this worker instance.</summary>
    public int LeaseSeconds { get; init; } = 300;
}

/// <summary>
/// Processes the notification outbox. Each notification is leased before dispatch so concurrent
/// workers cannot deliver it twice, retries wait for their scheduled time instead of retrying
/// immediately, and the failure reason is persisted instead of being discarded.
/// </summary>
public sealed class NotificationOutboxWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    ILogger<NotificationOutboxWorker> logger,
    NotificationOutboxWorkerOptions options) : BackgroundService
{
    private const int MaxFailureReasonLength = 1000;

    private readonly NotificationOutboxWorkerOptions _options = options;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.PollIntervalSeconds));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error while processing notification outbox batch.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task ProcessBatchAsync(CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IModule5Store>();
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var now = clock.GetUtcNow().UtcDateTime;
        var batch = await store.ClaimDueNotificationsAsync(
            now,
            Math.Clamp(_options.BatchSize, 1, 200),
            TimeSpan.FromSeconds(Math.Max(1, _options.LeaseSeconds)),
            ct);

        if (batch.Count == 0)
        {
            return;
        }

        var deliveryTime = now;
        foreach (var item in batch)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                // A preference changed after enqueue must stop email delivery too (FR-NOT-8).
                if (string.Equals(item.Channel, NotificationChannel.Email, StringComparison.Ordinal) &&
                    !await store.IsEmailDeliveryEnabledAsync(item.UserId, item.Type, ct))
                {
                    item.Status = NotificationStatus.Sent;
                    item.SentAt = deliveryTime;
                    item.FailureReason = null;
                    item.NextAttemptAt = null;
                    continue;
                }

                await DeliverAsync(emailSender, item, ct);
                item.Status = NotificationStatus.Sent;
                item.SentAt = deliveryTime;
                item.FailureReason = null;
                item.NextAttemptAt = null;
            }
            catch (Exception ex)
            {
                ApplyFailure(item, ex.Message, deliveryTime);
                logger.LogError(
                    ex,
                    "Notification {NotificationId} ({Channel}) attempt {Attempts} failed.",
                    item.Id,
                    item.Channel,
                    item.Attempts);
            }
        }

        await store.SaveChangesAsync(ct);
    }

    private static Task DeliverAsync(IEmailSender emailSender, NotificationOutbox item, CancellationToken ct)
    {
        if (string.Equals(item.Channel, NotificationChannel.Email, StringComparison.Ordinal))
        {
            return emailSender.SendAsync(
                new EmailMessage(item.UserId, item.Subject, item.Body, item.Id),
                ct);
        }

        if (string.Equals(item.Channel, NotificationChannel.InApp, StringComparison.Ordinal))
        {
            // The inbox row is the delivery. No external provider is involved.
            return Task.CompletedTask;
        }

        // No SMS provider is approved or configured yet. Failing explicitly keeps the record
        // honest and preserves the reason instead of pretending the message was sent.
        throw new InvalidOperationException(
            $"No delivery provider is configured for the '{item.Channel}' channel.");
    }

    private void ApplyFailure(NotificationOutbox item, string reason, DateTime nowUtc)
    {
        item.FailureReason = Truncate(reason, MaxFailureReasonLength);

        if (item.Attempts >= Math.Max(1, _options.MaxAttempts))
        {
            item.Status = NotificationStatus.Failed;
            item.NextAttemptAt = null;
            return;
        }

        item.Status = NotificationStatus.Queued;
        item.NextAttemptAt = nowUtc.Add(Backoff(item.Attempts));
    }

    /// <summary>Exponential backoff: base, 2x base, 4x base, ... capped by MaxBackoffSeconds.</summary>
    private TimeSpan Backoff(int attempts)
    {
        var baseSeconds = Math.Max(1, _options.BaseBackoffSeconds);
        var capSeconds = Math.Max(baseSeconds, _options.MaxBackoffSeconds);
        var exponent = Math.Clamp(attempts - 1, 0, 20);
        var seconds = (double)baseSeconds * Math.Pow(2, exponent);
        return TimeSpan.FromSeconds(Math.Min(seconds, capSeconds));
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];
}
