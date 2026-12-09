namespace SANAD.Application.Features.Donations;

public sealed class PaymentSimulationService(
    IDonationStore store,
    IPaymentWebhookService webhookService,
    IPaymentGateway gateway) : IPaymentSimulationService
{
    public async Task<ServiceResult<WebhookOutcome>> SimulateAsync(
        string userId,
        string gatewayRef,
        bool succeeded,
        CancellationToken cancellationToken = default)
    {
        if (!gateway.SupportsSimulation)
        {
            return ServiceResult<WebhookOutcome>.Failure(
                ServiceStatus.Conflict,
                "Payment simulation is not available for the configured gateway.");
        }

        var donor = await store.GetDonorByUserIdAsync(userId, cancellationToken);
        var transaction = await store.GetTransactionByGatewayRefAsync(gatewayRef, cancellationToken);
        if (donor is null || transaction is null)
        {
            return NotFound();
        }

        var donation = await store.GetDonationAsync(transaction.DonationId, cancellationToken);
        if (donation is null || donation.DonorId != donor.Id)
        {
            return NotFound();
        }

        var flag = succeeded ? "true" : "false";
        var payload = $"{{\"gatewayRef\":\"{transaction.GatewayRef}\",\"succeeded\":{flag}}}";
        var outcome = await webhookService.HandleVerifiedAsync(
            new GatewayWebhookEvent(transaction.GatewayRef, succeeded),
            payload,
            cancellationToken);

        return ServiceResult<WebhookOutcome>.Ok(outcome);
    }

    private static ServiceResult<WebhookOutcome> NotFound() =>
        ServiceResult<WebhookOutcome>.Failure(ServiceStatus.NotFound, "Payment not found.");
}
