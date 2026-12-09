using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Reports;
using SANAD.Domain.Constants;
using SANAD.Infrastructure.Persistence;
using SANAD.Infrastructure.Reports;

namespace SANAD.IntegrationTests;

public sealed class ReceiptPdfTests(SanadWebApplicationFactory factory) : DonationTestBase(factory)
{
    [Theory]
    [InlineData("ar")]
    [InlineData("en")]
    [InlineData(null)]
    public async Task Donor_Downloads_A_Receipt_Pdf_In_Each_Language(string? lang)
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token, 250m);
        await PayAsync(donation);

        var suffix = lang is null ? string.Empty : $"?lang={lang}";
        var response = await SendAsync(HttpMethod.Get, $"/api/donations/{donation.DonationId}/receipt/pdf{suffix}", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync();
        AssertIsPdf(bytes);

        var hash = Assert.Single(response.Headers.GetValues("X-Report-Sha256"));
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(bytes)), hash);

        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
                       ?? response.Content.Headers.ContentDisposition?.FileName;
        Assert.StartsWith("receipt-SN-", fileName?.Trim('"'), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pending_Donation_Has_No_Pdf_Receipt()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);

        var response = await SendAsync(HttpMethod.Get, $"/api/donations/{donation.DonationId}/receipt/pdf", token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Another_Donor_Cannot_Download_The_Pdf_Receipt()
    {
        var owner = await CreateTokenAsync(AppRoles.Donor);
        var other = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(owner);
        await PayAsync(donation);

        var response = await SendAsync(HttpMethod.Get, $"/api/donations/{donation.DonationId}/receipt/pdf", other);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Pdf_Receipt_Requires_A_Donor_Token()
    {
        var response = await SendAsync(HttpMethod.Get, $"/api/donations/{Guid.NewGuid()}/receipt/pdf", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Guest_Downloads_A_Pdf_Receipt_Only_With_The_Issued_Token()
    {
        var created = await Client.PostAsJsonAsync(
            "/api/donations/guest",
            new { amount = 90m, receiptEmail = "guest-pdf@example.com" });
        var guest = (await ReadApiAsync<GuestDonationResponse>(created)).Data!;

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var donation = await db.Donations.SingleAsync(item => item.Id == guest.DonationId);
            donation.MarkSucceeded(DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        var ok = await Client.GetAsync(
            $"/api/donations/guest/{guest.DonationId}/receipt/pdf?token={guest.ReceiptToken}&lang=en");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        AssertIsPdf(await ok.Content.ReadAsByteArrayAsync());

        var wrong = await Client.GetAsync(
            $"/api/donations/guest/{guest.DonationId}/receipt/pdf?token=00000000000000000000000000000000");
        Assert.Equal(HttpStatusCode.NotFound, wrong.StatusCode);
    }

    [Theory]
    [InlineData(ReportLanguage.Arabic)]
    [InlineData(ReportLanguage.English)]
    public void Renderer_Produces_A_Pdf_For_Each_Language(ReportLanguage language)
    {
        var receipt = new DonationReceiptDto(
            Guid.NewGuid(),
            "SN-TEST-0001",
            "Guest donor",
            "General fund",
            250m,
            5m,
            "EGP",
            "Succeeded",
            new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 9, 10, 1, 0, DateTimeKind.Utc),
            "SANAD");

        var bytes = new DonationReceiptPdfRenderer().Render(receipt, language);

        AssertIsPdf(bytes);
    }

    private static void AssertIsPdf(byte[] bytes)
    {
        Assert.True(bytes.Length > 500, $"PDF is unexpectedly small ({bytes.Length} bytes).");
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }
}

public sealed class ReportLanguageResolverTests
{
    [Theory]
    [InlineData("ar", null, ReportLanguage.Arabic)]
    [InlineData("EN", null, ReportLanguage.English)]
    [InlineData("en-US", null, ReportLanguage.English)]
    [InlineData(null, "en-US,en;q=0.9", ReportLanguage.English)]
    [InlineData(null, "ar-EG,ar;q=0.9", ReportLanguage.Arabic)]
    [InlineData("fr", "en", ReportLanguage.English)]
    [InlineData("fr", null, ReportLanguage.Arabic)]
    [InlineData(null, null, ReportLanguage.Arabic)]
    [InlineData("", "", ReportLanguage.Arabic)]
    public void Resolve_Uses_Query_Then_Header_Then_Arabic(
        string? requested,
        string? acceptLanguage,
        ReportLanguage expected)
    {
        Assert.Equal(expected, ReportLanguageResolver.Resolve(requested, acceptLanguage));
    }
}
