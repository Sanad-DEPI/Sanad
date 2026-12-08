using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Audit;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

/// <summary>
/// Fund allocation. The run allocates confirmed donations to eligible verified cases by priority
/// and never authorizes or executes a payout. The list lets the Manager review the results.
/// Endpoint paths are proposed and pending approval.
/// </summary>
[ApiController]
[Route("api/allocations")]
[Authorize(Roles = AppRoles.Manager)]
public sealed class AllocationsController(
    IAllocationService allocationService,
    IAllocationReleaseService releaseService,
    IAuditTrail auditTrail) : ControllerBase
{
    [HttpPost("run")]
    [ProducesResponseType(typeof(ApiResponse<AllocationRunResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<AllocationRunResultDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RunAsync(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<AllocationRunResultDto>.Fail("Token has no user identifier."));
        }

        var result = await allocationService.RunAsync(cancellationToken);
        if (result.Succeeded)
        {
            // An allocation run is a financial action. The run has no single entity id, so the
            // Manager actor, the action, and the outcome are recorded.
            await auditTrail.RecordAsync(
                userId,
                AuditActions.AllocationRunCompleted,
                AuditEntityNames.DonationAllocation,
                "run",
                "Completed",
                cancellationToken);
        }

        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AllocationDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AllocationDto>>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAsync(
        [FromQuery] Guid? caseId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await allocationService.GetAsync(caseId, page, pageSize, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Retries the outstanding allocation release for a withdrawn case. It is idempotent: amounts
    /// that are consumed or already released are skipped. Use it when a withdrawal reported that
    /// its allocation release needed attention.
    /// </summary>
    /// <response code="200">Number of release rows written (0 when nothing remained).</response>
    /// <response code="401">The token has no user identifier.</response>
    /// <response code="403">The caller is not the Manager.</response>
    [HttpPost("cases/{caseId:guid}/release")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReleaseCaseAllocationsAsync(
        [FromRoute] Guid caseId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<int>.Fail("Token has no user identifier."));
        }

        try
        {
            var released = await releaseService.ReleaseCaseWithdrawalAsync(caseId, cancellationToken);
            await auditTrail.RecordAsync(
                userId,
                AuditActions.AllocationReleaseRetried,
                AuditEntityNames.DonationAllocation,
                caseId.ToString(),
                $"Released:{released}",
                cancellationToken);

            return Ok(ApiResponse<int>.Ok(released));
        }
        catch (Exception)
        {
            return BadRequest(ApiResponse<int>.Fail(
                "The allocation release could not be completed. Try again later."));
        }
    }

    private string? GetUserId() =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? User.FindFirst("nameid")?.Value;
}
