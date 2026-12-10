namespace SANAD.Application.Features.Donations;

public interface IPaymentSimulationService
{
    Task<ServiceResult<WebhookOutcome>> SimulateAsync(
        string userId,
        string gatewayRef,
        bool succeeded,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<WebhookOutcome>> SimulateGuestAsync(
        string gatewayRef,
        string receiptToken,
        bool succeeded,
        CancellationToken cancellationToken = default);
}
