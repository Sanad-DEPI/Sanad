using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SANAD.Application.Features.Donations;
using SANAD.Infrastructure.Configuration;

namespace SANAD.Infrastructure.Payments;

public sealed class PaymobGateway(HttpClient http, PaymobOptions options, ILogger<PaymobGateway> logger) : IPaymentGateway
{
    private static readonly string[] SignedFields =
    [
        "amount_cents",
        "created_at",
        "currency",
        "error_occured",
        "has_parent_transaction",
        "id",
        "integration_id",
        "is_3d_secure",
        "is_auth",
        "is_capture",
        "is_refunded",
        "is_standalone_payment",
        "is_voided",
        "order.id",
        "owner",
        "pending",
        "source_data.pan",
        "source_data.sub_type",
        "source_data.type",
        "success"
    ];

    public string Name => "Paymob";

    public bool SupportsSimulation => false;

    public async Task<GatewayPaymentSession> CreatePaymentAsync(GatewayPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var cents = ToCents(request.Amount);
        var body = new Dictionary<string, object?>
        {
            ["amount"] = cents,
            ["currency"] = request.Currency,
            ["payment_methods"] = new[] { options.IntegrationId },
            ["items"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["name"] = "Donation",
                    ["amount"] = cents,
                    ["description"] = "Sanad donation",
                    ["quantity"] = 1
                }
            },
            ["billing_data"] = new Dictionary<string, object?>
            {
                ["first_name"] = options.BillingFirstName,
                ["last_name"] = options.BillingLastName,
                ["email"] = options.BillingEmail,
                ["phone_number"] = options.BillingPhone,
                ["apartment"] = "NA",
                ["floor"] = "NA",
                ["street"] = "NA",
                ["building"] = "NA",
                ["shipping_method"] = "NA",
                ["postal_code"] = "NA",
                ["city"] = "NA",
                ["country"] = "EG",
                ["state"] = "NA"
            },
            ["special_reference"] = request.DonationId.ToString(),
            ["notification_url"] = options.NotificationUrl,
            ["redirection_url"] = options.RedirectionUrl
        };

        if (request.ExpirySeconds is > 0)
        {
            body["expiration"] = request.ExpirySeconds.Value;
        }

        using var response = await PostAsync("v1/intention/", body, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Paymob create intention failed with status {StatusCode}.", (int)response.StatusCode);
            throw new PaymentGatewayException("The payment gateway rejected the payment request.");
        }

        using var document = ParseJson(text);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("client_secret", out var clientSecret)
            || clientSecret.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(clientSecret.GetString())
            || !root.TryGetProperty("intention_order_id", out var orderId)
            || orderId.ValueKind != JsonValueKind.Number)
        {
            throw new PaymentGatewayException("The payment gateway returned an unexpected response.");
        }

        var paymentUrl = $"{options.BaseUrl.TrimEnd('/')}/unifiedcheckout/"
                         + $"?publicKey={Uri.EscapeDataString(options.PublicKey)}"
                         + $"&clientSecret={Uri.EscapeDataString(clientSecret.GetString()!)}";

        return new GatewayPaymentSession(orderId.GetRawText(), paymentUrl);
    }

    public GatewayWebhookEvent? VerifyAndParseWebhook(string payload, IReadOnlyDictionary<string, string> parameters)
    {
        if (string.IsNullOrWhiteSpace(options.HmacSecret)
            || !parameters.TryGetValue("hmac", out var provided)
            || string.IsNullOrWhiteSpace(provided))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("obj", out var transaction)
                || transaction.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var signed = string.Concat(SignedFields.Select(path => ReadField(transaction, path)));
            var expected = Convert.ToHexStringLower(
                HMACSHA512.HashData(Encoding.UTF8.GetBytes(options.HmacSecret), Encoding.UTF8.GetBytes(signed)));

            var matches = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(provided.Trim().ToLowerInvariant()));
            if (!matches)
            {
                return null;
            }

            var gatewayRef = ReadField(transaction, "order.id");
            if (string.IsNullOrWhiteSpace(gatewayRef))
            {
                return null;
            }

            var transactionId = ReadField(transaction, "id");
            var ignore = ReadField(transaction, "pending") == "true"
                         || ReadField(transaction, "has_parent_transaction") == "true"
                         || ReadField(transaction, "is_refund") == "true"
                         || ReadField(transaction, "is_void") == "true";

            return new GatewayWebhookEvent(
                gatewayRef,
                ReadField(transaction, "success") == "true",
                ignore,
                string.IsNullOrWhiteSpace(transactionId) ? null : transactionId);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public async Task RefundAsync(
        string gatewayRef,
        string? gatewayTransactionId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default)
    {
        if (!long.TryParse(gatewayTransactionId, NumberStyles.None, CultureInfo.InvariantCulture, out var transactionId))
        {
            throw new PaymentGatewayException("The payment has no gateway transaction id to refund.");
        }

        var body = new Dictionary<string, object?>
        {
            ["transaction_id"] = transactionId,
            ["amount_cents"] = ToCents(amount)
        };

        using var response = await PostAsync("api/acceptance/void_refund/refund", body, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Paymob refund failed with status {StatusCode}.", (int)response.StatusCode);
            throw new PaymentGatewayException("The payment gateway rejected the refund.");
        }

        using var document = ParseJson(text);
        if (document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("success", out var success)
            && success.ValueKind == JsonValueKind.False)
        {
            throw new PaymentGatewayException("The payment gateway did not complete the refund.");
        }
    }

    private async Task<HttpResponseMessage> PostAsync(string path, object body, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, new Uri($"{options.BaseUrl.TrimEnd('/')}/{path}"));
        message.Headers.TryAddWithoutValidation("Authorization", $"Token {options.SecretKey}");
        message.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        try
        {
            return await http.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new PaymentGatewayException("The payment gateway could not be reached.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new PaymentGatewayException("The payment gateway timed out.", exception);
        }
    }

    private static JsonDocument ParseJson(string text)
    {
        try
        {
            return JsonDocument.Parse(text);
        }
        catch (JsonException exception)
        {
            throw new PaymentGatewayException("The payment gateway returned an unreadable response.", exception);
        }
    }

    private static long ToCents(decimal amount) => (long)Math.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);

    private static string ReadField(JsonElement element, string path)
    {
        var current = element;
        foreach (var segment in path.Split('.'))
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(segment, out current))
            {
                return string.Empty;
            }
        }

        return current.ValueKind switch
        {
            JsonValueKind.String => current.GetString() ?? string.Empty,
            JsonValueKind.Number => current.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => string.Empty
        };
    }
}
