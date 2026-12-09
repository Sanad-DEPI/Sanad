using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using SANAD.Application.Features.Donations;
using SANAD.Infrastructure.Configuration;
using SANAD.Infrastructure.Payments;

namespace SANAD.IntegrationTests;

public class FakePaymentGatewayTests
{
    private const string Secret = "unit-test-secret";

    private static FakePaymentGateway Create(bool disabled = false, string secret = Secret) =>
        new(new FakeGatewayOptions { WebhookSecret = secret }, disabled, NullLogger<FakePaymentGateway>.Instance);

    private static string Sign(string payload, string secret = Secret) => Convert.ToHexStringLower(
        HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload)));

    private static IReadOnlyDictionary<string, string> Parameters(string? signature) =>
        signature is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string> { ["hmac"] = signature };

    [Fact]
    public async Task CreatePayment_ReturnsUniqueReferencesAndUrlEndingWithReference()
    {
        var gateway = Create();
        var request = new GatewayPaymentRequest(Guid.NewGuid(), 100m, "EGP");

        var first = await gateway.CreatePaymentAsync(request);
        var second = await gateway.CreatePaymentAsync(request);

        Assert.NotEqual(first.GatewayRef, second.GatewayRef);
        Assert.EndsWith(first.GatewayRef, first.PaymentUrl);
    }

    [Fact]
    public void SupportsSimulation_IsTrueWhenEnabledAndFalseWhenDisabled()
    {
        Assert.True(Create().SupportsSimulation);
        Assert.False(Create(disabled: true).SupportsSimulation);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Verify_ValidSignature_ReturnsEvent(bool succeeded)
    {
        var flag = succeeded ? "true" : "false";
        var payload = $"{{\"gatewayRef\":\"fake-1\",\"succeeded\":{flag}}}";

        var result = Create().VerifyAndParseWebhook(payload, Parameters(Sign(payload)));

        Assert.NotNull(result);
        Assert.Equal("fake-1", result.GatewayRef);
        Assert.Equal(succeeded, result.Succeeded);
        Assert.False(result.Ignore);
    }

    [Fact]
    public void Verify_UppercaseSignature_IsAccepted()
    {
        const string payload = "{\"gatewayRef\":\"fake-1\",\"succeeded\":true}";

        var result = Create().VerifyAndParseWebhook(payload, Parameters(Sign(payload).ToUpperInvariant()));

        Assert.NotNull(result);
    }

    [Fact]
    public void Verify_SignatureFromAnotherSecret_ReturnsNull()
    {
        const string payload = "{\"gatewayRef\":\"fake-1\",\"succeeded\":true}";

        var result = Create().VerifyAndParseWebhook(payload, Parameters(Sign(payload, "another-secret")));

        Assert.Null(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Verify_MissingOrBlankSignature_ReturnsNull(string? signature)
    {
        const string payload = "{\"gatewayRef\":\"fake-1\",\"succeeded\":true}";

        var result = Create().VerifyAndParseWebhook(payload, Parameters(signature));

        Assert.Null(result);
    }

    [Fact]
    public void Verify_WithoutConfiguredSecret_ReturnsNullEvenWithMatchingSignature()
    {
        const string payload = "{\"gatewayRef\":\"fake-1\",\"succeeded\":true}";

        var result = Create(secret: string.Empty).VerifyAndParseWebhook(payload, Parameters(Sign(payload, string.Empty)));

        Assert.Null(result);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"gatewayRef\":\"fake-1\"}")]
    [InlineData("{\"succeeded\":true}")]
    [InlineData("{\"gatewayRef\":\"fake-1\",\"succeeded\":\"yes\"}")]
    [InlineData("{\"gatewayRef\":\"  \",\"succeeded\":true}")]
    [InlineData("{\"gatewayRef\":5,\"succeeded\":true}")]
    public void Verify_ValidSignatureButInvalidPayload_ReturnsNull(string payload)
    {
        var result = Create().VerifyAndParseWebhook(payload, Parameters(Sign(payload)));

        Assert.Null(result);
    }

    [Fact]
    public async Task Refund_WhenEnabled_Completes()
    {
        await Create().RefundAsync("fake-1", null, 100m, "EGP");
    }

    [Fact]
    public async Task Disabled_CreatePaymentAndRefund_Throw()
    {
        var gateway = Create(disabled: true);

        await Assert.ThrowsAsync<PaymentGatewayException>(() =>
            gateway.CreatePaymentAsync(new GatewayPaymentRequest(Guid.NewGuid(), 100m, "EGP")));
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.RefundAsync("fake-1", null, 100m, "EGP"));
    }

    [Fact]
    public void Disabled_RejectsWebhookEvenWithValidSignature()
    {
        const string payload = "{\"gatewayRef\":\"fake-1\",\"succeeded\":true}";

        var result = Create(disabled: true).VerifyAndParseWebhook(payload, Parameters(Sign(payload)));

        Assert.Null(result);
    }
}
