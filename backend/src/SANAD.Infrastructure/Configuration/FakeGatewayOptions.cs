namespace SANAD.Infrastructure.Configuration;

public sealed class FakeGatewayOptions
{
    public const string SectionName = "Payments:Fake";

    public string WebhookSecret { get; set; } = string.Empty;

    public string PaymentBaseUrl { get; set; } = "http://localhost:5174/payments/fake";
}
