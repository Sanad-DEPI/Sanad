using System.Security.Cryptography;
using System.Text;
using SANAD.Domain.Models;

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

        return await ProcessPaymentAsync(transaction, succeeded, cancellationToken);
    }

    public async Task<ServiceResult<WebhookOutcome>> SimulateGuestAsync(
        string gatewayRef,
        string receiptToken,
        bool succeeded,
        CancellationToken cancellationToken = default)
    {
        if (!gateway.SupportsSimulation)
        {
            return ServiceResult<WebhookOutcome>.Failure(
                ServiceStatus.Conflict,
                "Payment simulation is not available for the configured gateway.");
        }

        var transaction = await store.GetTransactionByGatewayRefAsync(gatewayRef, cancellationToken);
        var donation = transaction is null
            ? null
            : await store.GetDonationAsync(transaction.DonationId, cancellationToken);
        if (donation?.DonorId is not null
            || donation?.GuestReceiptToken is null
            || string.IsNullOrWhiteSpace(receiptToken)
            || !TokensMatch(donation.GuestReceiptToken, receiptToken))
        {
            return NotFound();
        }

        return await ProcessPaymentAsync(transaction!, succeeded, cancellationToken);
    }

    private async Task<ServiceResult<WebhookOutcome>> ProcessPaymentAsync(
        PaymentTransaction transaction,
        bool succeeded,
        CancellationToken cancellationToken)
    {
        var flag = succeeded ? "true" : "false";
        var payload = $"{{\"gatewayRef\":\"{transaction.GatewayRef}\",\"succeeded\":{flag}}}";
        var outcome = await webhookService.HandleVerifiedAsync(
            new GatewayWebhookEvent(transaction.GatewayRef, succeeded),
            payload,
            cancellationToken);

        return ServiceResult<WebhookOutcome>.Ok(outcome);
    }

    private static bool TokensMatch(string expectedToken, string suppliedToken)
    {
        var expected = Encoding.UTF8.GetBytes(expectedToken);
        var supplied = Encoding.UTF8.GetBytes(suppliedToken.Trim());
        return expected.Length == supplied.Length
               && CryptographicOperations.FixedTimeEquals(expected, supplied);
    }

    private static ServiceResult<WebhookOutcome> NotFound() =>
        ServiceResult<WebhookOutcome>.Failure(ServiceStatus.NotFound, "Payment not found.");
}
