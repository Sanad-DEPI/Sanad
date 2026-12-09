using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Donations;

namespace SANAD.API.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(IPaymentWebhookService webhookService) : ControllerBase
{
    private const int MaxPayloadBytes = 64 * 1024;

    [HttpPost("webhook")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> WebhookAsync(CancellationToken cancellationToken)
    {
        if (Request.ContentLength is > MaxPayloadBytes)
        {
            return BadRequest(ApiResponse<string>.Fail("Payload is too large."));
        }

        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(payload) || payload.Length > MaxPayloadBytes)
        {
            return BadRequest(ApiResponse<string>.Fail("Payload is missing or too large."));
        }

        var parameters = Request.Query.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.ToString(),
            StringComparer.OrdinalIgnoreCase);

        var outcome = await webhookService.HandleAsync(payload, parameters, cancellationToken);
        return outcome switch
        {
            WebhookOutcome.Processed or WebhookOutcome.Duplicate or WebhookOutcome.Ignored =>
                Ok(ApiResponse<string>.Ok(outcome.ToString())),
            WebhookOutcome.InvalidSignature =>
                Unauthorized(ApiResponse<string>.Fail("Invalid signature.")),
            _ => NotFound(ApiResponse<string>.Fail("Unknown payment reference."))
        };
    }
}
