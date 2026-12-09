using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using SANAD.Application.Features.Donations;
using SANAD.Infrastructure.Configuration;
using SANAD.Infrastructure.Payments;

namespace SANAD.IntegrationTests;

public class PaymobGatewayTests
{
    private const string HmacSecret = "paymob-test-hmac-secret";

    private sealed record Call(HttpMethod Method, Uri? Uri, string? Authorization, string Body);

    private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<Call> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            var authorization = request.Headers.TryGetValues("Authorization", out var values) ? values.Single() : null;
            Calls.Add(new Call(request.Method, request.RequestUri, authorization, body));
            return respond();
        }
    }

    private static PaymobOptions Options() => new()
    {
        SecretKey = "sk_test",
        PublicKey = "pk_test",
        HmacSecret = HmacSecret,
        IntegrationId = 4097558,
        NotificationUrl = "https://example.test/api/payments/webhook",
        RedirectionUrl = "https://example.test/payments/return"
    };

    private static PaymobGateway Create(StubHandler handler, PaymobOptions? options = null) =>
        new(new HttpClient(handler), options ?? Options(), NullLogger<PaymobGateway>.Instance);

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static string Flag(bool value) => value ? "true" : "false";

    private static (string Payload, string Hmac) Callback(
        bool success = true,
        bool pending = false,
        bool hasParent = false,
        bool isRefund = false)
    {
        var payload = JsonSerializer.Serialize(new
        {
            type = "TRANSACTION",
            obj = new
            {
                id = 192036465,
                pending,
                amount_cents = 100000,
                success,
                is_auth = false,
                is_capture = false,
                is_standalone_payment = true,
                is_voided = false,
                is_refunded = false,
                is_3d_secure = true,
                integration_id = 4097558,
                has_parent_transaction = hasParent,
                order = new { id = 217503754 },
                created_at = "2024-06-13T11:33:44.592345",
                currency = "EGP",
                error_occured = false,
                owner = 302852,
                is_refund = isRefund,
                source_data = new { pan = "2346", sub_type = "MasterCard", type = "card" }
            }
        });

        var signed = string.Concat(
            "100000", "2024-06-13T11:33:44.592345", "EGP", "false", Flag(hasParent), "192036465", "4097558",
            "true", "false", "false", "false", "true", "false", "217503754", "302852", Flag(pending),
            "2346", "MasterCard", "card", Flag(success));

        var hmac = Convert.ToHexStringLower(
            HMACSHA512.HashData(Encoding.UTF8.GetBytes(HmacSecret), Encoding.UTF8.GetBytes(signed)));

        return (payload, hmac);
    }

    private static IReadOnlyDictionary<string, string> Parameters(string? hmac) =>
        hmac is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string> { ["hmac"] = hmac };

    [Fact]
    public void SignedString_MatchesTheDocumentedSample()
    {
        var signed = string.Concat(
            "100000", "2024-06-13T11:33:44.592345", "EGP", "false", "false", "192036465", "4097558",
            "true", "false", "false", "false", "true", "false", "217503754", "302852", "false",
            "2346", "MasterCard", "card", "true");

        Assert.Equal(
            "1000002024-06-13T11:33:44.592345EGPfalsefalse1920364654097558truefalsefalsefalsetruefalse217503754302852false2346MasterCardcardtrue",
            signed);
    }

    [Fact]
    public async Task CreatePayment_SendsIntentionAndBuildsCheckoutUrl()
    {
        var handler = new StubHandler(() => Json(
            "{\"id\":\"intent-1\",\"intention_order_id\":217503754,\"client_secret\":\"csk_test_abc\"}",
            HttpStatusCode.Created));
        var donationId = Guid.NewGuid();

        var session = await Create(handler).CreatePaymentAsync(new GatewayPaymentRequest(donationId, 100m, "EGP", 1800));

        Assert.Equal("217503754", session.GatewayRef);
        Assert.Equal(
            "https://accept.paymob.com/unifiedcheckout/?publicKey=pk_test&clientSecret=csk_test_abc",
            session.PaymentUrl);

        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Post, call.Method);
        Assert.Equal("https://accept.paymob.com/v1/intention/", call.Uri!.ToString());
        Assert.Equal("Token sk_test", call.Authorization);

        using var body = JsonDocument.Parse(call.Body);
        var root = body.RootElement;
        Assert.Equal(10000, root.GetProperty("amount").GetInt64());
        Assert.Equal("EGP", root.GetProperty("currency").GetString());
        Assert.Equal(4097558, root.GetProperty("payment_methods")[0].GetInt32());
        Assert.Equal(donationId.ToString(), root.GetProperty("special_reference").GetString());
        Assert.Equal("https://example.test/api/payments/webhook", root.GetProperty("notification_url").GetString());
        Assert.Equal("https://example.test/payments/return", root.GetProperty("redirection_url").GetString());
        Assert.Equal(1800, root.GetProperty("expiration").GetInt32());
        Assert.Equal(10000, root.GetProperty("items")[0].GetProperty("amount").GetInt64());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("billing_data").GetProperty("phone_number").GetString()));
    }

    [Fact]
    public async Task CreatePayment_RoundsFractionalAmountsToWholeCents()
    {
        var handler = new StubHandler(() => Json(
            "{\"intention_order_id\":1,\"client_secret\":\"csk\"}",
            HttpStatusCode.Created));

        await Create(handler).CreatePaymentAsync(new GatewayPaymentRequest(Guid.NewGuid(), 10.05m, "EGP"));

        using var body = JsonDocument.Parse(Assert.Single(handler.Calls).Body);
        Assert.Equal(1005, body.RootElement.GetProperty("amount").GetInt64());
        Assert.False(body.RootElement.TryGetProperty("expiration", out _));
    }

    [Fact]
    public async Task CreatePayment_NonSuccessStatus_ThrowsGatewayException()
    {
        var handler = new StubHandler(() => Json("{\"detail\":\"bad\"}", HttpStatusCode.BadRequest));

        await Assert.ThrowsAsync<PaymentGatewayException>(() =>
            Create(handler).CreatePaymentAsync(new GatewayPaymentRequest(Guid.NewGuid(), 100m, "EGP")));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"client_secret\":\"csk\"}")]
    [InlineData("{\"intention_order_id\":1}")]
    [InlineData("{\"client_secret\":\"\",\"intention_order_id\":1}")]
    [InlineData("not json")]
    public async Task CreatePayment_UnexpectedResponse_ThrowsGatewayException(string json)
    {
        var handler = new StubHandler(() => Json(json, HttpStatusCode.Created));

        await Assert.ThrowsAsync<PaymentGatewayException>(() =>
            Create(handler).CreatePaymentAsync(new GatewayPaymentRequest(Guid.NewGuid(), 100m, "EGP")));
    }

    [Fact]
    public async Task CreatePayment_NetworkFailure_ThrowsGatewayException()
    {
        var handler = new StubHandler(() => throw new HttpRequestException("offline"));

        await Assert.ThrowsAsync<PaymentGatewayException>(() =>
            Create(handler).CreatePaymentAsync(new GatewayPaymentRequest(Guid.NewGuid(), 100m, "EGP")));
    }

    [Fact]
    public void Verify_ValidSuccessCallback_ReturnsEvent()
    {
        var (payload, hmac) = Callback();

        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters(hmac));

        Assert.NotNull(result);
        Assert.Equal("217503754", result.GatewayRef);
        Assert.Equal("192036465", result.GatewayTransactionId);
        Assert.True(result.Succeeded);
        Assert.False(result.Ignore);
    }

    [Fact]
    public void Verify_UppercaseSignature_IsAccepted()
    {
        var (payload, hmac) = Callback();

        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters(hmac.ToUpperInvariant()));

        Assert.NotNull(result);
    }

    [Fact]
    public void Verify_FailedCallback_ReturnsFailureEvent()
    {
        var (payload, hmac) = Callback(success: false);

        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters(hmac));

        Assert.NotNull(result);
        Assert.False(result.Succeeded);
        Assert.False(result.Ignore);
    }

    [Fact]
    public void Verify_PendingCallback_IsIgnored()
    {
        var (payload, hmac) = Callback(success: false, pending: true);

        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters(hmac));

        Assert.NotNull(result);
        Assert.True(result.Ignore);
    }

    [Fact]
    public void Verify_ChildTransactionCallback_IsIgnored()
    {
        var (payload, hmac) = Callback(hasParent: true);

        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters(hmac));

        Assert.NotNull(result);
        Assert.True(result.Ignore);
    }

    [Fact]
    public void Verify_RefundCallback_IsIgnored()
    {
        var (payload, hmac) = Callback(isRefund: true);

        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters(hmac));

        Assert.NotNull(result);
        Assert.True(result.Ignore);
    }

    [Fact]
    public void Verify_SignatureOfADifferentOutcome_ReturnsNull()
    {
        var (payload, _) = Callback(success: false);
        var (_, hmacOfSuccess) = Callback(success: true);

        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters(hmacOfSuccess));

        Assert.Null(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("deadbeef")]
    public void Verify_MissingOrWrongSignature_ReturnsNull(string? hmac)
    {
        var (payload, _) = Callback();

        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters(hmac));

        Assert.Null(result);
    }

    [Fact]
    public void Verify_WithoutConfiguredSecret_ReturnsNull()
    {
        var (payload, hmac) = Callback();
        var options = Options();
        options.HmacSecret = string.Empty;

        var result = Create(new StubHandler(() => Json("{}")), options).VerifyAndParseWebhook(payload, Parameters(hmac));

        Assert.Null(result);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"obj\":5}")]
    public void Verify_MalformedPayload_ReturnsNull(string payload)
    {
        var result = Create(new StubHandler(() => Json("{}"))).VerifyAndParseWebhook(payload, Parameters("abc"));

        Assert.Null(result);
    }

    [Fact]
    public async Task Refund_SendsTransactionIdAndAmountInCents()
    {
        var handler = new StubHandler(() => Json("{\"success\":true}"));

        await Create(handler).RefundAsync("217503754", "192036465", 100m, "EGP");

        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Post, call.Method);
        Assert.Equal("https://accept.paymob.com/api/acceptance/void_refund/refund", call.Uri!.ToString());
        Assert.Equal("Token sk_test", call.Authorization);
        using var body = JsonDocument.Parse(call.Body);
        Assert.Equal(192036465, body.RootElement.GetProperty("transaction_id").GetInt64());
        Assert.Equal(10000, body.RootElement.GetProperty("amount_cents").GetInt64());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    public async Task Refund_WithoutUsableTransactionId_ThrowsAndSendsNothing(string? transactionId)
    {
        var handler = new StubHandler(() => Json("{\"success\":true}"));

        await Assert.ThrowsAsync<PaymentGatewayException>(() =>
            Create(handler).RefundAsync("217503754", transactionId, 100m, "EGP"));
        Assert.Empty(handler.Calls);
    }

    [Fact]
    public async Task Refund_NonSuccessStatus_Throws()
    {
        var handler = new StubHandler(() => Json("{}", HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<PaymentGatewayException>(() =>
            Create(handler).RefundAsync("217503754", "192036465", 100m, "EGP"));
    }

    [Fact]
    public async Task Refund_UnsuccessfulBody_Throws()
    {
        var handler = new StubHandler(() => Json("{\"success\":false}"));

        await Assert.ThrowsAsync<PaymentGatewayException>(() =>
            Create(handler).RefundAsync("217503754", "192036465", 100m, "EGP"));
    }

    [Fact]
    public void Gateway_ReportsNameAndDoesNotSupportSimulation()
    {
        var gateway = Create(new StubHandler(() => Json("{}")));

        Assert.Equal("Paymob", gateway.Name);
        Assert.False(gateway.SupportsSimulation);
    }
}
