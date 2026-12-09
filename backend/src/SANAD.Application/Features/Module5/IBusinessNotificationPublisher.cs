namespace SANAD.Application.Features.Module5;

/// <summary>
/// Turns committed business events into notification-outbox rows. Implementations resolve the
/// recipient from the owning module's identifiers and only ever write a notification; they never
/// change business state and they never fail the operation that produced the event.
/// </summary>
public interface IBusinessNotificationPublisher
{
    Task CaseStatusChangedAsync(Guid caseId, string status, CancellationToken cancellationToken = default);

    Task DonationSucceededAsync(Guid donationId, CancellationToken cancellationToken = default);

    Task PayoutExecutedAsync(Guid payoutId, CancellationToken cancellationToken = default);

    Task NeedsFundedAsync(IReadOnlyCollection<Guid> needIds, CancellationToken cancellationToken = default);
}
