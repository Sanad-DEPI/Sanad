using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SANAD.Application.Features.Scoring;

namespace SANAD.Infrastructure.Services;

public sealed class ScoringRefreshWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ScoringRefreshWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = timeProvider.GetUtcNow();
            var nextUtcDay = new DateTimeOffset(now.UtcDateTime.Date.AddDays(1), TimeSpan.Zero);
            await Task.Delay(nextUtcDay - now, timeProvider, stoppingToken);

            using var scope = scopeFactory.CreateScope();
            var scoring = scope.ServiceProvider.GetRequiredService<IScoringService>();
            logger.LogInformation("Starting daily UTC priority refresh.");
            await scoring.RefreshDailyAsync(stoppingToken);
        }
    }
}
