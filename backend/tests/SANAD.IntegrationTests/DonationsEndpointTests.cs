using System.Net;
using SANAD.Application.Features.Donations;
using SANAD.Domain.Constants;

namespace SANAD.IntegrationTests;

public sealed class DonationsEndpointTests(SanadWebApplicationFactory factory) : DonationTestBase(factory)
{
    [Fact]
    public async Task Categories_WithoutToken_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/api/donation-categories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Categories_Donor_ReturnsActiveCategories()
    {
        await GetOrCreateCategoryIdAsync();
        var token = await CreateTokenAsync(AppRoles.Donor);

        var response = await Client.SendAsync(GetWithToken("/api/donation-categories", token));
        var body = await ReadApiAsync<IReadOnlyList<DonationCategoryDto>>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        Assert.Contains(body.Data, category => category.Name == DonationCategoryNames.General);
    }

    [Fact]
    public async Task Create_Donor_ReturnsCreatedPendingDonationWithPaymentUrl()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);

        var donation = await CreateDonationAsync(token, 100m);

        Assert.NotEqual(Guid.Empty, donation.DonationId);
        Assert.Equal(100m, donation.Amount);
        Assert.Equal(0m, donation.FeeAmount);
        Assert.Equal("EGP", donation.Currency);
        Assert.False(string.IsNullOrWhiteSpace(donation.PaymentUrl));
        Assert.StartsWith("fake-", GatewayRefOf(donation));

        var mine = await ListMineAsync(token);
        var stored = Assert.Single(mine);
        Assert.Equal("Pending", stored.Status);
        Assert.Null(stored.ConfirmedAt);
    }

    [Fact]
    public async Task Create_WithoutToken_ReturnsUnauthorized()
    {
        var categoryId = await GetOrCreateCategoryIdAsync();

        var response = await SendAsync(HttpMethod.Post, "/api/donations", null, new { categoryId, amount = 100m });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_Manager_ReturnsForbidden()
    {
        var categoryId = await GetOrCreateCategoryIdAsync();
        var token = await CreateTokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Post, "/api/donations", token, new { categoryId, amount = 100m });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_MissingAmount_ReturnsBadRequest()
    {
        var categoryId = await GetOrCreateCategoryIdAsync();
        var token = await CreateTokenAsync(AppRoles.Donor);

        var response = await SendAsync(HttpMethod.Post, "/api/donations", token, new { categoryId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(2000000)]
    [InlineData(10.555)]
    public async Task Create_InvalidAmount_ReturnsBadRequestAndStoresNothing(double amount)
    {
        var categoryId = await GetOrCreateCategoryIdAsync();
        var token = await CreateTokenAsync(AppRoles.Donor);

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/donations",
            token,
            new { categoryId, amount = (decimal)amount });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ListMineAsync(token));
    }

    [Fact]
    public async Task Create_UnknownCategory_ReturnsBadRequest()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/donations",
            token,
            new { categoryId = Guid.NewGuid(), amount = 100m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ListMine_ReturnsOnlyOwnDonationsWithoutInternalFields()
    {
        var firstToken = await CreateTokenAsync(AppRoles.Donor);
        var secondToken = await CreateTokenAsync(AppRoles.Donor);
        await CreateDonationAsync(firstToken, 150m);
        await CreateDonationAsync(secondToken, 250m);

        var response = await Client.SendAsync(GetWithToken("/api/donations/mine", firstToken));
        var json = await response.Content.ReadAsStringAsync();
        var body = await ReadApiAsync<IReadOnlyList<DonationDto>>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        var item = Assert.Single(body.Data);
        Assert.Equal(150m, item.Amount);
        Assert.Equal(DonationCategoryNames.General, item.CategoryName);
        Assert.DoesNotContain("\"userId\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"gatewayRef\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"payloadHash\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListMine_Manager_ReturnsForbidden()
    {
        var token = await CreateTokenAsync(AppRoles.Manager);

        var response = await Client.SendAsync(GetWithToken("/api/donations/mine", token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ListAll_Donor_ReturnsForbidden()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);

        var response = await Client.SendAsync(GetWithToken("/api/donations", token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(AppRoles.Manager)]
    [InlineData(AppRoles.Treasurer)]
    public async Task ListAll_Staff_ReturnsDonations(string role)
    {
        var donorToken = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(donorToken, 120m);
        var staffToken = await CreateTokenAsync(role);

        var response = await Client.SendAsync(GetWithToken("/api/donations?page=1&pageSize=100", staffToken));
        var body = await ReadApiAsync<IReadOnlyList<DonationDto>>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        Assert.Contains(body.Data, item => item.Id == donation.DonationId);
    }

    [Fact]
    public async Task Refund_Donor_ReturnsForbidden()
    {
        var donorToken = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(donorToken);
        await PayAsync(donation);

        var response = await SendAsync(HttpMethod.Post, $"/api/donations/{donation.DonationId}/refund", donorToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Refund_UnknownDonation_ReturnsNotFound()
    {
        var managerToken = await CreateTokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Post, $"/api/donations/{Guid.NewGuid()}/refund", managerToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Refund_PendingDonation_ReturnsConflict()
    {
        var donorToken = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(donorToken);
        var managerToken = await CreateTokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Post, $"/api/donations/{donation.DonationId}/refund", managerToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Refund_SucceededDonation_MarksRefundedAndRejectsSecondRefund()
    {
        var donorToken = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(donorToken);
        await PayAsync(donation);
        var managerToken = await CreateTokenAsync(AppRoles.Manager);

        var response = await SendAsync(HttpMethod.Post, $"/api/donations/{donation.DonationId}/refund", managerToken);
        var body = await ReadApiAsync<DonationDto>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body.Data);
        Assert.Equal("Refunded", body.Data.Status);
        Assert.Equal("Refunded", Assert.Single(await ListMineAsync(donorToken)).Status);

        var second = await SendAsync(HttpMethod.Post, $"/api/donations/{donation.DonationId}/refund", managerToken);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }
}
