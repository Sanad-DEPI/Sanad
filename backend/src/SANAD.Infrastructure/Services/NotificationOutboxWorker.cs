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
    public int MaxAttempts { get; init; } = 3;
    public int BaseBackoffSeconds { get; init; } = 10;
}

public interface INotificationSender
{
    Task SendAsync(NotificationOutbox notification, CancellationToken ct);
}

public sealed class NotificationOutboxWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    ILogger<NotificationOutboxWorker> logger,
    NotificationOutboxWorkerOptions? options = null) : BackgroundService
{
    private readonly NotificationOutboxWorkerOptions _options = options ?? new NotificationOutboxWorkerOptions();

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

            await Task.Delay(interval, stoppingToken);
        }
    }

    public async Task ProcessBatchAsync(CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IModule5Store>();
        var sender = scope.ServiceProvider.GetService<INotificationSender>();

        var queued = await store.GetNotificationsAsync(
            NotificationStatus.Queued,
            Math.Clamp(_options.BatchSize, 1, 200),
            ct);

        if (queued.Count == 0)
        {
            return;
        }

        foreach (var item in queued)
        {
            ct.ThrowIfCancellationRequested();
            item.Attempts += 1;

            if (sender is null)
            {
                MarkRetryOrDead(item, "No notification delivery provider is configured.");
                logger.LogWarning(
                    "Notification {NotificationId} ({Channel}) attempt {Attempts} failed: no sender configured.",
                    item.Id, item.Channel, item.Attempts);
                continue;
            }

            try
            {
                await sender.SendAsync(item, ct);
                item.Status = NotificationStatus.Sent;
                item.SentAt = clock.GetUtcNow().UtcDateTime;
            }
            catch (Exception ex)
            {
                MarkRetryOrDead(item, ex.Message);
                logger.LogError(
                    ex,
                    "Notification {NotificationId} ({Channel}) attempt {Attempts} failed.",
                    item.Id, item.Channel, item.Attempts);
            }
        }

        await store.SaveChangesAsync(ct);
    }

    private void MarkRetryOrDead(NotificationOutbox item, string reason)
    {
        var maxAttempts = Math.Max(1, _options.MaxAttempts);
        if (item.Attempts >= maxAttempts)
        {
            item.Status = NotificationStatus.Failed;
        }
        else
        {
            item.Status = NotificationStatus.Queued;
            _ = reason;
        }
    }
}
