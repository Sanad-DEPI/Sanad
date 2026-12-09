using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Donations;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

[ApiController]
[Route("api/dev/payments")]
public sealed class DevPaymentsController(
    IPaymentSimulationService simulationService,
    IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost("simulate")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SimulateAsync([FromBody] SimulatePaymentRequest request, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        ServiceResult<WebhookOutcome> result;
        if (!string.IsNullOrWhiteSpace(request.ReceiptToken))
        {
            result = await simulationService.SimulateGuestAsync(
                request.GatewayRef!,
                request.ReceiptToken,
                request.Succeeded!.Value,
                cancellationToken);
        }
        else
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized(ApiResponse<string>.Fail("Authentication or a guest receipt token is required."));
            }

            if (!User.IsInRole(AppRoles.Donor))
            {
                return Forbid();
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? User.FindFirst("sub")?.Value
                         ?? User.FindFirst("nameid")?.Value;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(ApiResponse<string>.Fail("Token has no user identifier."));
            }

            result = await simulationService.SimulateAsync(
                userId,
                request.GatewayRef!,
                request.Succeeded!.Value,
                cancellationToken);
        }

        if (result.Succeeded)
        {
            return Ok(ApiResponse<string>.Ok(result.Value.ToString()));
        }

        var body = ApiResponse<string>.Fail(result.Error ?? "Payment not found.");
        return result.Status == ServiceStatus.Conflict ? Conflict(body) : NotFound(body);
    }
}
