using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SANAD.Application.Features.Donations;
using SANAD.Infrastructure.Configuration;

namespace SANAD.Infrastructure.Payments;

public sealed class FakePaymentGateway(FakeGatewayOptions options, bool disabled, ILogger<FakePaymentGateway> logger) : IPaymentGateway
{
    public string Name => "FakeGateway";

    public bool SupportsSimulation => !disabled;

    public Task<GatewayPaymentSession> CreatePaymentAsync(GatewayPaymentRequest request, CancellationToken cancellationToken = default)
    {
        EnsureEnabled();

        var gatewayRef = $"fake-{Guid.NewGuid():N}";
        var paymentUrl = $"{options.PaymentBaseUrl.TrimEnd('/')}/{gatewayRef}";
        return Task.FromResult(new GatewayPaymentSession(gatewayRef, paymentUrl));
    }

    public GatewayWebhookEvent? VerifyAndParseWebhook(string payload, IReadOnlyDictionary<string, string> parameters)
    {
        if (disabled
            || string.IsNullOrWhiteSpace(options.WebhookSecret)
            || !parameters.TryGetValue("hmac", out var provided)
            || string.IsNullOrWhiteSpace(provided))
        {
            return null;
        }

        var expected = Convert.ToHexStringLower(
            HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.WebhookSecret), Encoding.UTF8.GetBytes(payload)));

        var matches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(provided.Trim().ToLowerInvariant()));
        if (!matches)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("gatewayRef", out var reference)
                || reference.ValueKind != JsonValueKind.String
                || !root.TryGetProperty("succeeded", out var succeeded)
                || succeeded.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                return null;
            }

            var gatewayRef = reference.GetString();
            return string.IsNullOrWhiteSpace(gatewayRef)
                ? null
                : new GatewayWebhookEvent(gatewayRef, succeeded.GetBoolean());
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public Task RefundAsync(
        string gatewayRef,
        string? gatewayTransactionId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default)
    {
        EnsureEnabled();

        logger.LogInformation("Fake gateway recorded a refund for {GatewayRef}.", gatewayRef);
        return Task.CompletedTask;
    }

    private void EnsureEnabled()
    {
        if (disabled)
        {
            throw new PaymentGatewayException("The fake payment gateway is disabled in Production.");
        }
    }
}
