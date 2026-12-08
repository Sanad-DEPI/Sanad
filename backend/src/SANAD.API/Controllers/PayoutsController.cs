using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Audit;
using SANAD.Application.Features.Payouts;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

/// <summary>
/// Payout workflow: Manager authorizes, Payout Auditor reviews, Treasurer executes.
/// Responses carry only the anonymous Case ID, never family identity.
/// Endpoint paths are proposed and pending approval.
/// </summary>
[ApiController]
[Route("api/payouts")]
public sealed class PayoutsController(
    IPayoutService payoutService,
    IAuditTrail auditTrail) : ControllerBase
{
    private const string PayoutRoles = $"{AppRoles.Manager},{AppRoles.PayoutAuditor},{AppRoles.Treasurer}";

    [HttpPost]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreatePayoutRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PayoutDto>.Fail("Token has no valid user identifier."));
        }

        var result = await payoutService.CreateAsync(userId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return PayoutResult(result);
        }

        await auditTrail.RecordAsync(
            userId, AuditActions.PayoutCreated, AuditEntityNames.Payout,
            result.Data!.Id.ToString(), "Requested", cancellationToken);

        return Created($"/api/payouts/{result.Data.Id}", result);
    }

    [HttpGet]
    [Authorize(Roles = PayoutRoles)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PayoutDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PayoutDto>>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAsync(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await payoutService.GetAsync(status, page, pageSize, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = PayoutRoles)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        return PayoutResult(await payoutService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost("{id:guid}/authorize")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> AuthorizeAsync(
        [FromRoute] Guid id,
        [FromBody] AuthorizePayoutRequest? request,
        CancellationToken cancellationToken) =>
        ActAsync(
            id,
            AuditActions.PayoutAuthorized,
            userId => payoutService.AuthorizeAsync(id, userId, request ?? new AuthorizePayoutRequest(), cancellationToken));

    [HttpPost("{id:guid}/audit/approve")]
    [Authorize(Roles = AppRoles.PayoutAuditor)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> ApproveAuditAsync(
        [FromRoute] Guid id,
        [FromBody] PayoutDecisionRequest? request,
        CancellationToken cancellationToken) =>
        ActAsync(
            id,
            AuditActions.PayoutAuditApproved,
            userId => payoutService.ApproveAuditAsync(id, userId, request ?? new PayoutDecisionRequest(), cancellationToken));

    [HttpPost("{id:guid}/audit/return")]
    [Authorize(Roles = AppRoles.PayoutAuditor)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> ReturnAuditAsync(
        [FromRoute] Guid id,
        [FromBody] PayoutDecisionRequest? request,
        CancellationToken cancellationToken) =>
        ActAsync(
            id,
            AuditActions.PayoutAuditReturned,
            userId => payoutService.ReturnAuditAsync(id, userId, request ?? new PayoutDecisionRequest(), cancellationToken));

    [HttpPost("{id:guid}/execute")]
    [Authorize(Roles = AppRoles.Treasurer)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> ExecuteAsync(
        [FromRoute] Guid id,
        [FromBody] ExecutePayoutRequest request,
        CancellationToken cancellationToken) =>
        ActAsync(
            id,
            AuditActions.PayoutExecuted,
            userId => payoutService.ExecuteAsync(id, userId, request, cancellationToken));

    [HttpPost("{id:guid}/fail")]
    [Authorize(Roles = AppRoles.Treasurer)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> MarkFailedAsync([FromRoute] Guid id, CancellationToken cancellationToken) =>
        ActAsync(
            id,
            AuditActions.PayoutFailed,
            userId => payoutService.MarkFailedAsync(id, userId, cancellationToken));

    /// <summary>
    /// Retries only the case-closure step of an executed final payout whose closure failed.
    /// The transfer is never executed again.
    /// </summary>
    [HttpPost("{id:guid}/reconcile-closure")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> ReconcileClosureAsync([FromRoute] Guid id, CancellationToken cancellationToken) =>
        ActAsync(
            id,
            AuditActions.PayoutClosureReconciled,
            userId => payoutService.ReconcileClosureAsync(id, userId, cancellationToken));

    [HttpPost("{id:guid}/retry")]
    [Authorize(Roles = AppRoles.Treasurer)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PayoutDto>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> RetryAsync([FromRoute] Guid id, CancellationToken cancellationToken) =>
        ActAsync(
            id,
            AuditActions.PayoutRetried,
            userId => payoutService.RetryAsync(id, userId, cancellationToken));

    private async Task<IActionResult> ActAsync(
        Guid payoutId,
        string auditAction,
        Func<string, Task<ApiResponse<PayoutDto>>> action)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PayoutDto>.Fail("Token has no valid user identifier."));
        }

        var result = await action(userId);
        if (result.Succeeded)
        {
            await auditTrail.RecordAsync(
                userId,
                auditAction,
                AuditEntityNames.Payout,
                payoutId.ToString(),
                result.Data?.Status,
                CancellationToken.None);
        }

        return PayoutResult(result);
    }

    private IActionResult PayoutResult(ApiResponse<PayoutDto> result)
    {
        if (result.Succeeded)
        {
            return Ok(result);
        }

        return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
            ? NotFound(result)
            : BadRequest(result);
    }

    private string? GetUserId()
    {
        var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? User.FindFirst("sub")?.Value
                 ?? User.FindFirst("nameid")?.Value;
        return string.IsNullOrWhiteSpace(id) ? null : id;
    }
}
