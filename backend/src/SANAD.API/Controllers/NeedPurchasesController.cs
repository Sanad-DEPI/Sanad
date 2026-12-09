using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Audit;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

[ApiController]
[Route("api/need-purchases")]
public sealed class NeedPurchasesController(
    IAllocationService allocations,
    IAuditTrail auditTrail) : ControllerBase
{
    [HttpPost("needs/{needId:guid}")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<NeedPurchaseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<NeedPurchaseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<NeedPurchaseDto>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<NeedPurchaseDto>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestAsync(
        Guid needId,
        [FromBody] CreateNeedPurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<NeedPurchaseDto>.Fail("Token has no user identifier."));
        }

        var result = await allocations.RequestNeedPurchaseAsync(
            needId,
            userId,
            GetRoles(),
            request,
            cancellationToken);

        if (result.Succeeded && result.Data is not null)
        {
            await auditTrail.RecordAsync(
                userId,
                AuditActions.NeedPurchaseRequested,
                AuditEntityNames.SpecificNeedPurchase,
                result.Data.Id.ToString(),
                "Requested",
                cancellationToken);
        }

        return result.Succeeded ? StatusCode(StatusCodes.Status201Created, result) : ToError(result);
    }

    [HttpPost("{purchaseId:guid}/complete")]
    [Authorize(Roles = AppRoles.Treasurer)]
    [ProducesResponseType(typeof(ApiResponse<NeedPurchaseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<NeedPurchaseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<NeedPurchaseDto>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<NeedPurchaseDto>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CompleteAsync(
        Guid purchaseId,
        [FromBody] CompleteNeedPurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<NeedPurchaseDto>.Fail("Token has no user identifier."));
        }

        var result = await allocations.CompleteNeedPurchaseAsync(
            purchaseId,
            userId,
            GetRoles(),
            request.Reference,
            cancellationToken);

        if (result.Succeeded)
        {
            await auditTrail.RecordAsync(
                userId,
                AuditActions.NeedPurchaseCompleted,
                AuditEntityNames.SpecificNeedPurchase,
                purchaseId.ToString(),
                "Completed",
                cancellationToken);
        }

        return result.Succeeded ? Ok(result) : ToError(result);
    }

    private IActionResult ToError(ApiResponse<NeedPurchaseDto> result)
    {
        var message = result.Message ?? string.Empty;
        if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(result);
        }

        return message.StartsWith("Only ", StringComparison.OrdinalIgnoreCase)
            ? StatusCode(StatusCodes.Status403Forbidden, result)
            : Conflict(result);
    }

    private string? GetUserId() =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? User.FindFirst("nameid")?.Value;

    private IReadOnlyCollection<string> GetRoles() =>
        User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList();
}
