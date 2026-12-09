using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Donations;
using SANAD.Domain.Constants;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public abstract class DonationTestBase(SanadWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    protected async Task<Guid> GetOrCreateCategoryIdAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var existing = await db.DonationCategories
            .FirstOrDefaultAsync(category => category.Name == DonationCategoryNames.General && category.IsActive);
        if (existing is not null)
        {
            return existing.Id;
        }

        var created = DonationCategory.Create(DonationCategoryNames.General);
        db.DonationCategories.Add(created);
        await db.SaveChangesAsync();
        return created.Id;
    }

    protected async Task<string> CreateTokenAsync(string role)
    {
        var (email, password) = await CreateUserAsync(role);
        return await LoginAsync(email, password);
    }

    protected async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request);
    }

    protected async Task<CreateDonationResponse> CreateDonationAsync(string donorToken, decimal amount = 100m)
    {
        var categoryId = await GetOrCreateCategoryIdAsync();
        var response = await SendAsync(HttpMethod.Post, "/api/donations", donorToken, new { categoryId, amount });
        var body = await ReadApiAsync<CreateDonationResponse>(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(body.Succeeded);
        Assert.NotNull(body.Data);
        return body.Data;
    }

    protected async Task<IReadOnlyList<DonationDto>> ListMineAsync(string donorToken)
    {
        var response = await Client.SendAsync(GetWithToken("/api/donations/mine", donorToken));
        var body = await ReadApiAsync<IReadOnlyList<DonationDto>>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        return body.Data;
    }

    protected static string GatewayRefOf(CreateDonationResponse donation) => donation.PaymentUrl.Split('/').Last();

    protected static string WebhookPayload(string gatewayRef, bool succeeded)
    {
        var flag = succeeded ? "true" : "false";
        return $"{{\"gatewayRef\":\"{gatewayRef}\",\"succeeded\":{flag}}}";
    }

    protected static string Sign(string payload) => Convert.ToHexStringLower(
        HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(SanadWebApplicationFactory.WebhookSecret),
            Encoding.UTF8.GetBytes(payload)));

    protected async Task<HttpResponseMessage> SendWebhookAsync(string payload, string? signature)
    {
        var url = signature is null ? "/api/payments/webhook" : $"/api/payments/webhook?hmac={signature}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        return await Client.SendAsync(request);
    }

    protected async Task PayAsync(CreateDonationResponse donation, bool succeeded = true)
    {
        var payload = WebhookPayload(GatewayRefOf(donation), succeeded);
        var response = await SendWebhookAsync(payload, Sign(payload));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
