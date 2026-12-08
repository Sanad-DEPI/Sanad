using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Persistence;
using SANAD.Infrastructure.Services;

namespace SANAD.IntegrationTests;

public sealed class NotificationsEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string Url = "/api/notifications";

    [Fact]
    public async Task Inbox_ReturnsOnlyOwnNotifications_NewestFirst()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Donor);
        var token = await LoginAsync(email, password);
        var userId = await UserIdAsync(email);
        var otherUserId = Guid.NewGuid().ToString("N");

        var mine = await SeedNotificationsAsync(userId, 30);
        var theirs = await SeedNotificationsAsync(otherUserId, 3);

        var response = await Client.SendAsync(GetWithToken($"{Url}?take=10", token));
        var body = await ReadApiAsync<List<NotificationOutboxDto>>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        Assert.Equal(10, body.Data.Count);
        Assert.All(body.Data, item => Assert.Equal(userId, item.UserId));
        Assert.DoesNotContain(body.Data, item => theirs.Contains(item.Id));

        // Newest first: the most recently created of my notifications is on top.
        Assert.Equal(mine[^1], body.Data[0].Id);
        Assert.Equal(mine[^2], body.Data[1].Id);

        // Paging reaches older notifications instead of dropping them.
        var secondPage = await Client.SendAsync(GetWithToken($"{Url}?take=10&skip=25", token));
        var secondPageBody = await ReadApiAsync<List<NotificationOutboxDto>>(secondPage);
        Assert.Equal(5, secondPageBody.Data!.Count);
    }

    [Fact]
    public async Task UnreadCount_And_MarkRead_ChangeOwnStateOnly()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Donor);
        var token = await LoginAsync(email, password);
        var userId = await UserIdAsync(email);
        var ids = await SeedNotificationsAsync(userId, 2);

        var countResponse = await Client.SendAsync(GetWithToken($"{Url}/unread-count", token));
        Assert.Equal(2, (await ReadApiAsync<int>(countResponse)).Data);

        var markResponse = await Client.SendAsync(PostWithToken($"{Url}/{ids[0]}/read", token));
        Assert.Equal(HttpStatusCode.OK, markResponse.StatusCode);

        Assert.Equal(1, (await ReadApiAsync<int>(await Client.SendAsync(GetWithToken($"{Url}/unread-count", token)))).Data);

        var unreadOnly = await Client.SendAsync(GetWithToken($"{Url}?unreadOnly=true", token));
        var unreadBody = await ReadApiAsync<List<NotificationOutboxDto>>(unreadOnly);
        Assert.Single(unreadBody.Data!);
        Assert.Equal(ids[1], unreadBody.Data![0].Id);
        Assert.True(unreadBody.Data[0].ReadAt is null);

        Assert.True(await IsReadAsync(ids[0]));
        Assert.False(await IsReadAsync(ids[1]));
    }

    [Fact]
    public async Task CannotMarkAnotherUsersNotificationRead()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Donor);
        var token = await LoginAsync(email, password);
        var foreign = (await SeedNotificationsAsync(Guid.NewGuid().ToString("N"), 1))[0];

        var response = await Client.SendAsync(PostWithToken($"{Url}/{foreign}/read", token));

        // Not-owned and missing are indistinguishable to the caller.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(await IsReadAsync(foreign));
    }

    [Fact]
    public async Task MarkAllRead_OnlyAffectsTheCallersNotifications()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Donor);
        var token = await LoginAsync(email, password);
        var userId = await UserIdAsync(email);
        await SeedNotificationsAsync(userId, 3);
        var foreign = (await SeedNotificationsAsync(Guid.NewGuid().ToString("N"), 2));

        var response = await Client.SendAsync(PostWithToken($"{Url}/read-all", token));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await ReadApiAsync<int>(await Client.SendAsync(GetWithToken($"{Url}/unread-count", token)))).Data);

        foreach (var id in foreign)
        {
            Assert.False(await IsReadAsync(id));
        }
    }

    [Fact]
    public async Task Inbox_RequiresAuthentication()
    {
        var response = await Client.GetAsync(Url);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Worker_LeasesDueNotificationsAndPersistsFailureReasonWithBackoff()
    {
        var userId = Guid.NewGuid().ToString("N");
        var notificationId = await SeedSmsNotificationAsync(userId);

        using var scope = Factory.Services.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IModule5Store>();
        var now = DateTime.UtcNow;

        var claimed = await store.ClaimDueNotificationsAsync(now, 50, TimeSpan.FromMinutes(5), CancellationToken.None);
        var mine = Assert.Single(claimed, item => item.Id == notificationId);
        Assert.Equal(1, mine.Attempts);
        Assert.NotNull(mine.LastAttemptAt);
        Assert.True(mine.NextAttemptAt > now);

        // A second worker cannot claim the leased row.
        var secondClaim = await store.ClaimDueNotificationsAsync(now, 50, TimeSpan.FromMinutes(5), CancellationToken.None);
        Assert.DoesNotContain(secondClaim, item => item.Id == notificationId);

        // The SMS channel has no provider, so the failure and its reason must be preserved.
        var worker = Factory.Services.GetServices<IHostedService>().OfType<NotificationOutboxWorker>().Single();
        await MakeDueAsync(notificationId);
        await worker.ProcessBatchAsync();

        using (var verifyScope = Factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await db.Set<NotificationOutbox>().SingleAsync(item => item.Id == notificationId);

            Assert.Equal(NotificationStatus.Queued, stored.Status);
            Assert.False(string.IsNullOrWhiteSpace(stored.FailureReason));
            Assert.Contains("SMS", stored.FailureReason, StringComparison.OrdinalIgnoreCase);
            Assert.Null(stored.SentAt);
            Assert.True(stored.NextAttemptAt > DateTime.UtcNow.AddSeconds(1));
        }

        // Retry budgeting: a notification at the attempt limit becomes terminally Failed.
        for (var attempt = 0; attempt < 6; attempt++)
        {
            await MakeDueAsync(notificationId);
            await worker.ProcessBatchAsync();
        }

        using (var finalScope = Factory.Services.CreateScope())
        {
            var db = finalScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await db.Set<NotificationOutbox>().SingleAsync(item => item.Id == notificationId);
            Assert.Equal(NotificationStatus.Failed, stored.Status);
            Assert.False(string.IsNullOrWhiteSpace(stored.FailureReason));
            Assert.Null(stored.NextAttemptAt);
        }
    }

    private async Task<List<Guid>> SeedNotificationsAsync(string userId, int count)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ids = new List<Guid>();

        for (var index = 0; index < count; index++)
        {
            var notification = new NotificationOutbox
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Type = NotificationType.MonthlyReminder,
                Channel = NotificationChannel.Email,
                Subject = $"تذكير {index}",
                Body = "يرجى متابعة الحساب",
                Status = NotificationStatus.Sent,
                CreatedAt = DateTime.UtcNow.AddMinutes(index),
                SentAt = DateTime.UtcNow.AddMinutes(index)
            };

            ids.Add(notification.Id);
            db.Set<NotificationOutbox>().Add(notification);
        }

        await db.SaveChangesAsync();
        return ids;
    }

    private async Task<Guid> SeedSmsNotificationAsync(string userId)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notification = new NotificationOutbox
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = NotificationType.MonthlyReminder,
            Channel = NotificationChannel.Sms,
            Subject = "تذكير عبر الرسائل",
            Body = "نص الرسالة",
            Status = NotificationStatus.Queued,
            CreatedAt = DateTime.UtcNow,
            NextAttemptAt = DateTime.UtcNow
        };

        db.Set<NotificationOutbox>().Add(notification);
        await db.SaveChangesAsync();
        return notification.Id;
    }

    private async Task MakeDueAsync(Guid notificationId)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.Set<NotificationOutbox>().SingleAsync(item => item.Id == notificationId);
        if (stored.Status == NotificationStatus.Queued)
        {
            stored.NextAttemptAt = DateTime.UtcNow.AddSeconds(-1);
            await db.SaveChangesAsync();
        }
    }

    private async Task<bool> IsReadAsync(Guid notificationId)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.Set<NotificationOutbox>().SingleAsync(item => item.Id == notificationId);
        return stored.ReadAt.HasValue;
    }

    private async Task<string> UserIdAsync(string email)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await db.Users.SingleAsync(item => item.Email == email)).Id;
    }

    private static HttpRequestMessage PostWithToken(string url, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(new { })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}
