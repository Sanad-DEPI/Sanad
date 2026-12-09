namespace SANAD.Application.Features.Donations;

public interface IPaymentSimulationService
{
    Task<ServiceResult<WebhookOutcome>> SimulateAsync(
        string userId,
        string gatewayRef,
        bool succeeded,
        CancellationToken cancellationToken = default);
}
