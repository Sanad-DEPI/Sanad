using Microsoft.Extensions.Logging;
using SANAD.Application.Features.Module5;

namespace SANAD.Infrastructure.Services;

/// <summary>
/// Development stand-in for a real email provider. It performs no network call and succeeds so the
/// outbox workflow can run end to end. Logs carry only identifiers: never the recipient address,
/// subject, body, or any beneficiary data.
///
/// To integrate a provider later, implement <see cref="IEmailSender"/> in this project and register
/// it instead; no other code changes.
/// </summary>
public sealed class MockEmailSender(ILogger<MockEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ct.ThrowIfCancellationRequested();

        logger.LogInformation(
            "Mock email accepted for notification {NotificationId}.",
            message.NotificationId);

        return Task.CompletedTask;
    }
}
