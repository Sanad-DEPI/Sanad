namespace SANAD.Infrastructure.Configuration;

public sealed class PaymobOptions
{
    public const string SectionName = "Payments:Paymob";

    public string BaseUrl { get; set; } = "https://accept.paymob.com";

    public string SecretKey { get; set; } = string.Empty;

    public string PublicKey { get; set; } = string.Empty;

    public string HmacSecret { get; set; } = string.Empty;

    public int IntegrationId { get; set; }

    public string NotificationUrl { get; set; } = string.Empty;

    public string RedirectionUrl { get; set; } = string.Empty;

    public string BillingFirstName { get; set; } = "Sanad";

    public string BillingLastName { get; set; } = "Donor";

    public string BillingEmail { get; set; } = "donations@sanad.example";

    public string BillingPhone { get; set; } = "+201000000000";
}
