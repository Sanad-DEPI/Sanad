namespace SANAD.Application.Features.Module5;

/// <summary>
/// Email delivery boundary. The application queues notifications through the outbox; the worker
/// hands Email-channel notifications to this abstraction. A real provider is added later by
/// registering another implementation, with no change to the outbox, worker, or callers.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}

public sealed record EmailMessage(
    string ToUserId,
    string Subject,
    string Body,
    Guid NotificationId);
