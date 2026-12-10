using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Reports;
using SANAD.Infrastructure.Configuration;
using SANAD.Infrastructure.Payments;
using SANAD.Infrastructure.Persistence.Repositories;
using SANAD.Infrastructure.Reports;

namespace SANAD.Infrastructure.DependencyInjection;

public static class DonationsServiceCollectionExtensions
{
    public static IServiceCollection AddDonationsModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var settings = configuration.GetSection(DonationSettings.SectionName).Get<DonationSettings>() ?? new DonationSettings();
        ValidateSettings(settings);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(settings);

        // Sanadawy (fake) gateway is always registered; it is disabled in production.
        var fakeOptions = configuration.GetSection(FakeGatewayOptions.SectionName).Get<FakeGatewayOptions>()
                          ?? new FakeGatewayOptions();
        var fakeDisabled = environment.IsProduction();

        services.AddSingleton<IPaymentGateway>(provider => new FakePaymentGateway(
            fakeOptions,
            fakeDisabled,
            provider.GetRequiredService<ILogger<FakePaymentGateway>>()));

        // Paymob is registered only when its configuration is complete; otherwise the
        // "paymob" payment method is unavailable (returns 503) instead of crashing startup.
        var paymobOptions = configuration.GetSection(PaymobOptions.SectionName).Get<PaymobOptions>()
                            ?? new PaymobOptions();
        try
        {
            ValidatePaymob(paymobOptions);
            services.AddSingleton(paymobOptions);
            services.AddHttpClient<IPaymentGateway, PaymobGateway>(client => client.Timeout = TimeSpan.FromSeconds(20));
        }
        catch (InvalidOperationException)
        {
            // Paymob not configured; leave it unregistered.
        }

        services.AddSingleton<IDonationReceiptPdfRenderer, DonationReceiptPdfRenderer>();
        services.AddScoped<IDonationStore, DonationStore>();
        services.AddScoped<IDonationService, DonationService>();
        services.AddScoped<IPaymentWebhookService, PaymentWebhookService>();
        services.AddScoped<IPaymentSimulationService, PaymentSimulationService>();
        services.AddScoped<IDonationExpiryService, DonationExpiryService>();
        services.AddHostedService<DonationExpiryBackgroundService>();

        return services;
    }

    private static void ValidateSettings(DonationSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Currency))
        {
            throw new InvalidOperationException("Donations:Currency is required.");
        }

        if (settings.MinAmount <= 0 || settings.MaxAmount < settings.MinAmount)
        {
            throw new InvalidOperationException("Donations amount limits are invalid.");
        }

        if (settings.FeePercentage < 0 || settings.FeePercentage > 100)
        {
            throw new InvalidOperationException("Donations:FeePercentage must be between 0 and 100.");
        }

        if (settings.ExpiryMinutes <= 0)
        {
            throw new InvalidOperationException("Donations:ExpiryMinutes must be greater than zero.");
        }
    }

    private static void ValidatePaymob(PaymobOptions options)
    {
        var missing = new List<string>();

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            missing.Add(nameof(options.SecretKey));
        }

        if (string.IsNullOrWhiteSpace(options.PublicKey))
        {
            missing.Add(nameof(options.PublicKey));
        }

        if (string.IsNullOrWhiteSpace(options.HmacSecret))
        {
            missing.Add(nameof(options.HmacSecret));
        }

        if (options.IntegrationId <= 0)
        {
            missing.Add(nameof(options.IntegrationId));
        }

        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _))
        {
            missing.Add(nameof(options.BaseUrl));
        }

        if (!Uri.TryCreate(options.NotificationUrl, UriKind.Absolute, out _))
        {
            missing.Add(nameof(options.NotificationUrl));
        }

        if (!Uri.TryCreate(options.RedirectionUrl, UriKind.Absolute, out _))
        {
            missing.Add(nameof(options.RedirectionUrl));
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"Payments:Paymob is not configured correctly. Missing or invalid: {string.Join(", ", missing)}.");
        }
    }
}
