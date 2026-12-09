using System.Net;
using System.Net.Http.Json;
using SANAD.Application.Common;
using SANAD.Application.Features.Donations;
using SANAD.Domain.Constants;

namespace SANAD.IntegrationTests;

public sealed class DevPaymentsEndpointTests(SanadWebApplicationFactory factory) : DonationTestBase(factory)
{
    private const string SimulateUrl = "/api/dev/payments/simulate";

    [Fact]
    public async Task Simulate_OwnDonationSuccess_MarksDonationSucceeded()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);

        var response = await SendAsync(
            HttpMethod.Post,
            SimulateUrl,
            token,
            new { gatewayRef = GatewayRefOf(donation), succeeded = true });
        var body = await ReadApiAsync<string>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Processed", body.Data);
        var stored = Assert.Single(await ListMineAsync(token));
        Assert.Equal("Succeeded", stored.Status);
        Assert.NotNull(stored.ConfirmedAt);
    }

    [Fact]
    public async Task Simulate_OwnDonationFailure_MarksDonationFailed()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);

        var response = await SendAsync(
            HttpMethod.Post,
            SimulateUrl,
            token,
            new { gatewayRef = GatewayRefOf(donation), succeeded = false });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Failed", Assert.Single(await ListMineAsync(token)).Status);
    }

    [Fact]
    public async Task Simulate_Replay_ReturnsDuplicateAndKeepsStatus()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);
        var payment = new { gatewayRef = GatewayRefOf(donation), succeeded = true };
        await SendAsync(HttpMethod.Post, SimulateUrl, token, payment);

        var response = await SendAsync(HttpMethod.Post, SimulateUrl, token, payment);
        var body = await ReadApiAsync<string>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Duplicate", body.Data);
        Assert.Equal("Succeeded", Assert.Single(await ListMineAsync(token)).Status);
    }

    [Fact]
    public async Task Simulate_AnotherDonorsPayment_ReturnsNotFoundAndChangesNothing()
    {
        var ownerToken = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(ownerToken);
        var otherToken = await CreateTokenAsync(AppRoles.Donor);
        await CreateDonationAsync(otherToken);

        var response = await SendAsync(
            HttpMethod.Post,
            SimulateUrl,
            otherToken,
            new { gatewayRef = GatewayRefOf(donation), succeeded = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Pending", Assert.Single(await ListMineAsync(ownerToken)).Status);
    }

    [Fact]
    public async Task Simulate_UnknownReference_ReturnsNotFound()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);

        var response = await SendAsync(
            HttpMethod.Post,
            SimulateUrl,
            token,
            new { gatewayRef = "fake-does-not-exist", succeeded = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Simulate_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Post,
            SimulateUrl,
            null,
            new { gatewayRef = "fake-1", succeeded = true });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Simulate_GuestDonationWithReceiptToken_SucceedsWithoutAccount()
    {
        var createdResponse = await Client.PostAsJsonAsync(
            "/api/donations/guest",
            new { amount = 100m, receiptEmail = "guest-sim@example.test" });
        var createdBody = await ReadApiAsync<GuestDonationResponse>(createdResponse);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = Assert.IsType<GuestDonationResponse>(createdBody.Data);

        var response = await SendAsync(
            HttpMethod.Post,
            SimulateUrl,
            null,
            new { gatewayRef = created.PaymentUrl.Split('/').Last(), succeeded = true, receiptToken = created.ReceiptToken });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var receipt = await Client.GetAsync(
            $"/api/donations/guest/{created.DonationId}/receipt?token={created.ReceiptToken}");
        Assert.Equal(HttpStatusCode.OK, receipt.StatusCode);
    }

    [Fact]
    public async Task Simulate_GuestDonationWithWrongReceiptToken_ReturnsNotFound()
    {
        var createdResponse = await Client.PostAsJsonAsync(
            "/api/donations/guest",
            new { amount = 100m, receiptEmail = "guest-sim@example.test" });
        var created = (await ReadApiAsync<GuestDonationResponse>(createdResponse)).Data!;

        var response = await SendAsync(
            HttpMethod.Post,
            SimulateUrl,
            null,
            new { gatewayRef = created.PaymentUrl.Split('/').Last(), succeeded = true, receiptToken = "wrong" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var receipt = await Client.GetAsync(
            $"/api/donations/guest/{created.DonationId}/receipt?token={created.ReceiptToken}");
        Assert.Equal(HttpStatusCode.Conflict, receipt.StatusCode);
    }

    [Fact]
    public async Task Simulate_Manager_ReturnsForbidden()
    {
        var token = await CreateTokenAsync(AppRoles.Manager);

        var response = await SendAsync(
            HttpMethod.Post,
            SimulateUrl,
            token,
            new { gatewayRef = "fake-1", succeeded = true });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("""{"succeeded":true}""")]
    [InlineData("""{"gatewayRef":"fake-1"}""")]
    [InlineData("""{"gatewayRef":"","succeeded":true}""")]
    public async Task Simulate_InvalidBody_ReturnsBadRequest(string json)
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        using var request = new HttpRequestMessage(HttpMethod.Post, SimulateUrl)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);
        var body = await ReadApiAsync<object>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(body.Succeeded);
    }
}
