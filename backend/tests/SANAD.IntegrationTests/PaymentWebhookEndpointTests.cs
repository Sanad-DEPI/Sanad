using System.Net;
using SANAD.Application.Common;
using SANAD.Domain.Constants;

namespace SANAD.IntegrationTests;

public sealed class PaymentWebhookEndpointTests(SanadWebApplicationFactory factory) : DonationTestBase(factory)
{
    [Fact]
    public async Task Webhook_ValidSuccessSignature_MarksDonationSucceeded()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);
        var payload = WebhookPayload(GatewayRefOf(donation), true);

        var response = await SendWebhookAsync(payload, Sign(payload));
        var body = await ReadApiAsync<string>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Processed", body.Data);
        var stored = Assert.Single(await ListMineAsync(token));
        Assert.Equal("Succeeded", stored.Status);
        Assert.NotNull(stored.ConfirmedAt);
    }

    [Fact]
    public async Task Webhook_ValidFailureSignature_MarksDonationFailed()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);

        await PayAsync(donation, succeeded: false);

        var stored = Assert.Single(await ListMineAsync(token));
        Assert.Equal("Failed", stored.Status);
        Assert.Null(stored.ConfirmedAt);
    }

    [Fact]
    public async Task Webhook_Replay_ReturnsDuplicateAndKeepsConfirmation()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);
        await PayAsync(donation);
        var confirmedAt = Assert.Single(await ListMineAsync(token)).ConfirmedAt;
        var payload = WebhookPayload(GatewayRefOf(donation), true);

        var response = await SendWebhookAsync(payload, Sign(payload));
        var body = await ReadApiAsync<string>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Duplicate", body.Data);
        var stored = Assert.Single(await ListMineAsync(token));
        Assert.Equal("Succeeded", stored.Status);
        Assert.Equal(confirmedAt, stored.ConfirmedAt);
    }

    [Fact]
    public async Task Webhook_FailureAfterSuccess_KeepsDonationSucceeded()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);
        await PayAsync(donation);

        var payload = WebhookPayload(GatewayRefOf(donation), false);
        var response = await SendWebhookAsync(payload, Sign(payload));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Succeeded", Assert.Single(await ListMineAsync(token)).Status);
    }

    [Fact]
    public async Task Webhook_InvalidSignature_ReturnsUnauthorizedAndChangesNothing()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);
        var payload = WebhookPayload(GatewayRefOf(donation), true);

        var response = await SendWebhookAsync(payload, new string('a', 64));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Pending", Assert.Single(await ListMineAsync(token)).Status);
    }

    [Fact]
    public async Task Webhook_MissingSignature_ReturnsUnauthorized()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);
        var payload = WebhookPayload(GatewayRefOf(donation), true);

        var response = await SendWebhookAsync(payload, null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Pending", Assert.Single(await ListMineAsync(token)).Status);
    }

    [Fact]
    public async Task Webhook_SignatureOfDifferentPayload_ReturnsUnauthorized()
    {
        var token = await CreateTokenAsync(AppRoles.Donor);
        var donation = await CreateDonationAsync(token);
        var signedFailure = Sign(WebhookPayload(GatewayRefOf(donation), false));
        var tamperedSuccess = WebhookPayload(GatewayRefOf(donation), true);

        var response = await SendWebhookAsync(tamperedSuccess, signedFailure);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Pending", Assert.Single(await ListMineAsync(token)).Status);
    }

    [Fact]
    public async Task Webhook_ValidSignatureForUnknownReference_ReturnsNotFound()
    {
        var payload = WebhookPayload("fake-does-not-exist", true);

        var response = await SendWebhookAsync(payload, Sign(payload));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Webhook_MalformedJsonWithValidSignature_ReturnsUnauthorized()
    {
        const string payload = "not json";

        var response = await SendWebhookAsync(payload, Sign(payload));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Webhook_EmptyBody_ReturnsBadRequest()
    {
        var response = await SendWebhookAsync(string.Empty, "abc");
        var body = await ReadApiAsync<string>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(body.Succeeded);
    }
}
