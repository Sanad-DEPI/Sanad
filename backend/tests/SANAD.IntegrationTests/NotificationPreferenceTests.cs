using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

/// <summary>
/// FR-NOT-8: a user can opt out of email for one notification type. In-app delivery stays, another
/// user's preferences are untouched, and an opt-out recorded before publishing selects the in-app
/// channel instead of email.
/// </summary>
public sealed class NotificationPreferenceTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Preferences_Are_User_Scoped_And_Applied_When_Publishing()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Donor);
        var token = await LoginAsync(email, password);
        var (otherEmail, otherPassword) = await CreateUserAsync(AppRoles.Donor);
        var otherToken = await LoginAsync(otherEmail, otherPassword);

        var initial = (await ReadApiAsync<List<NotificationPreferenceDto>>(
            await GetWithTokenAsync("/api/notifications/preferences", token))).Data!;
        Assert.Equal(NotificationType.All.Length, initial.Count);
        Assert.All(initial, item => Assert.True(item.EmailEnabled));

        var updated = await PutPreferencesAsync(token, new[]
        {
            new { type = NotificationType.DonationImpact, emailEnabled = false }
        });
        Assert.True(updated.StatusCode == HttpStatusCode.OK, await updated.Content.ReadAsStringAsync());
        var saved = (await ReadApiAsync<List<NotificationPreferenceDto>>(updated)).Data!;
        Assert.False(saved.Single(item => item.Type == NotificationType.DonationImpact).EmailEnabled);
        Assert.True(saved.Single(item => item.Type == NotificationType.PayoutImpact).EmailEnabled);

        // Another user is not affected.
        var otherPrefs = (await ReadApiAsync<List<NotificationPreferenceDto>>(
            await GetWithTokenAsync("/api/notifications/preferences", otherToken))).Data!;
        Assert.All(otherPrefs, item => Assert.True(item.EmailEnabled));

        var created = await CreateDonationAsync(token);
        using (var scope = Factory.Services.CreateScope())
        {
            var publisher = scope.ServiceProvider.GetRequiredService<IBusinessNotificationPublisher>();
            await publisher.DonationSucceededAsync(created.DonationId);

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var notification = await db.Set<SANAD.Domain.Entities.NotificationOutbox>()
                .AsNoTracking()
                .SingleAsync(item => item.DonationId == created.DonationId);
            Assert.Equal(NotificationChannel.InApp, notification.Channel);
        }

        var invalid = await PutPreferencesAsync(token, new[] { new { type = "NotAType", emailEnabled = false } });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Preferences_Require_Authentication()
    {
        var response = await Client.GetAsync("/api/notifications/preferences");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private Task<HttpResponseMessage> PutPreferencesAsync(string token, object[] preferences)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/notifications/preferences")
        {
            Content = JsonContent.Create(new { preferences })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Client.SendAsync(request);
    }

    private Task<HttpResponseMessage> GetWithTokenAsync(string url, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Client.SendAsync(request);
    }

    private async Task<CreateDonationResponse> CreateDonationAsync(string token)
    {
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (!await db.DonationCategories.AnyAsync())
            {
                db.DonationCategories.AddRange(
                    SANAD.Domain.Models.DonationCategory.Create(DonationCategoryNames.General),
                    SANAD.Domain.Models.DonationCategory.Create(DonationCategoryNames.Education),
                    SANAD.Domain.Models.DonationCategory.Create(DonationCategoryNames.Health));
                await db.SaveChangesAsync();
            }
        }

        var categories = (await ReadApiAsync<List<DonationCategoryDto>>(
            await GetWithTokenAsync("/api/donation-categories", token))).Data!;

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/donations")
        {
            Content = JsonContent.Create(new { categoryId = categories.First().Id, amount = 90m })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await Client.SendAsync(request);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, raw);
        return (await ReadApiAsync<CreateDonationResponse>(response)).Data!;
    }
}
