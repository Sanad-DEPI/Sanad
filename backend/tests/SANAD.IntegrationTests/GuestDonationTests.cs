using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Common;
using SANAD.Application.Features.Donations;
using SANAD.Domain.Constants;
using SANAD.Domain.Enums;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

/// <summary>
/// FR-PAY-3, FR-PAY-5, FR-PAY-10 and FR-ROLE-13: a guest gives to the general fund without an
/// account, keeps no Donor link, and reads the receipt only with the issued token.
/// </summary>
public sealed class GuestDonationTests(SanadWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Guest_Can_Donate_And_Read_Own_Receipt_Only_After_Success()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/donations/guest",
            new { amount = 125.50m, receiptEmail = "guest@example.com" });
        var raw = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, raw);

        var created = (await ReadApiAsync<GuestDonationResponse>(response)).Data!;
        Assert.NotEqual(Guid.Empty, created.DonationId);
        Assert.False(string.IsNullOrWhiteSpace(created.ReceiptToken));

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var donation = await db.Donations.AsNoTracking().SingleAsync(item => item.Id == created.DonationId);
        Assert.Null(donation.DonorId);
        Assert.Null(donation.CategoryId);
        Assert.Equal("guest@example.com", donation.GuestReceiptEmail);
        Assert.Equal(DonationStatus.Pending, donation.Status);

        // A pending payment has no receipt.
        var pending = await Client.GetAsync(
            $"/api/donations/guest/{created.DonationId}/receipt?token={created.ReceiptToken}");
        Assert.Equal(HttpStatusCode.Conflict, pending.StatusCode);

        var tracked = await db.Donations.SingleAsync(item => item.Id == created.DonationId);
        tracked.MarkSucceeded(DateTime.UtcNow);
        await db.SaveChangesAsync();

        var receipt = await Client.GetAsync(
            $"/api/donations/guest/{created.DonationId}/receipt?token={created.ReceiptToken}");
        var receiptRaw = await receipt.Content.ReadAsStringAsync();
        Assert.True(receipt.StatusCode == HttpStatusCode.OK, receiptRaw);

        var dto = (await ReadApiAsync<DonationReceiptDto>(receipt)).Data!;
        Assert.Equal(created.DonationId, dto.DonationId);
        Assert.StartsWith("SN-", dto.ReceiptNumber, StringComparison.Ordinal);
        Assert.Equal(125.50m, dto.Amount);
        Assert.Equal("Guest donor", dto.DonorDisplayName);

        // A wrong token is indistinguishable from an unknown receipt.
        var wrong = await Client.GetAsync(
            $"/api/donations/guest/{created.DonationId}/receipt?token=00000000000000000000000000000000");
        Assert.Equal(HttpStatusCode.NotFound, wrong.StatusCode);
    }

    [Fact]
    public async Task Guest_Checkout_Rejects_Invalid_Receipt_Email()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/donations/guest",
            new { amount = 50m, receiptEmail = "not-an-email" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Donor_Receipt_Is_Not_Visible_To_Another_Donor()
    {
        var (ownerEmail, ownerPassword) = await CreateUserAsync(AppRoles.Donor);
        var owner = await LoginAsync(ownerEmail, ownerPassword);
        var (otherEmail, otherPassword) = await CreateUserAsync(AppRoles.Donor);
        var other = await LoginAsync(otherEmail, otherPassword);

        var created = await PostDonationAsync(owner);
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var donation = await db.Donations.SingleAsync(item => item.Id == created.DonationId);
            donation.MarkSucceeded(DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        var ownerResponse = await GetWithTokenAsync($"/api/donations/{created.DonationId}/receipt", owner);
        Assert.True(ownerResponse.StatusCode == HttpStatusCode.OK, await ownerResponse.Content.ReadAsStringAsync());

        var otherResponse = await GetWithTokenAsync($"/api/donations/{created.DonationId}/receipt", other);
        Assert.Equal(HttpStatusCode.NotFound, otherResponse.StatusCode);
    }

    [Fact]
    public void NationalId_Parser_Accepts_And_Rejects_The_Documented_Structure()
    {
        var today = new DateOnly(2026, 12, 8);

        Assert.True(EgyptianNationalId.TryParse("30001011234575", today, out var valid, out _));
        Assert.NotNull(valid);
        Assert.Equal(new DateOnly(2000, 1, 1), valid!.BirthDate);
        Assert.True(valid.IsMale); // The 13th digit is odd.
        Assert.Equal(26, valid.Age);

        Assert.True(EgyptianNationalId.TryParse("29912311234562", today, out var female, out _));
        Assert.False(female!.IsMale);

        Assert.False(EgyptianNationalId.TryParse("3000101123456", today, out _, out var shortError));
        Assert.Contains("14 digits", shortError);

        Assert.False(EgyptianNationalId.TryParse("10001011234567", today, out _, out var centuryError));
        Assert.Contains("2 or 3", centuryError);

        Assert.False(EgyptianNationalId.TryParse("30002301234567", today, out _, out var dateError));
        Assert.Contains("invalid birth date", dateError);

        Assert.False(EgyptianNationalId.TryParse("39901011234567", today, out _, out var futureError));
        Assert.Contains("future", futureError);
    }

    private async Task<CreateDonationResponse> PostDonationAsync(string token)
    {
        await EnsureCategoriesAsync();
        var categories = (await ReadApiAsync<List<DonationCategoryDto>>(
            await GetWithTokenAsync("/api/donation-categories", token))).Data!;
        var general = categories.First();

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/donations")
        {
            Content = JsonContent.Create(new { categoryId = general.Id, amount = 75m })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, raw);
        return (await ReadApiAsync<CreateDonationResponse>(response)).Data!;
    }

    private async Task EnsureCategoriesAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.DonationCategories.AnyAsync())
        {
            return;
        }

        db.DonationCategories.AddRange(
            SANAD.Domain.Models.DonationCategory.Create(DonationCategoryNames.General),
            SANAD.Domain.Models.DonationCategory.Create(DonationCategoryNames.Education),
            SANAD.Domain.Models.DonationCategory.Create(DonationCategoryNames.Health));
        await db.SaveChangesAsync();
    }

    private Task<HttpResponseMessage> GetWithTokenAsync(string url, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Client.SendAsync(request);
    }
}
