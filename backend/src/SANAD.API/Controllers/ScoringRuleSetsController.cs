using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Audit;
using SANAD.Application.Features.ScoringRules;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

/// <summary>
/// Scoring rule sets under the approved governance workflow:
/// Manager creates/edits a Draft -> Auditor reviews and records the outcome -> Manager approves ->
/// Manager activates. Activation requires both the Auditor review and the Manager approval.
/// </summary>
[ApiController]
[Route("api/scoring/rule-sets")]
[Authorize(Roles = $"{AppRoles.Manager},{AppRoles.Auditor}")]
public sealed class ScoringRuleSetsController(
    IScoringRuleSetService service,
    IAuditTrail auditTrail) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<ScoringRuleSetDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateScoringRuleSetRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<ScoringRuleSetDto>.Fail("Token has no user identifier."));
        }

        var created = await service.CreateAsync(request, userId, cancellationToken);

        // Creating a draft is a scoring-parameter change and part of the audited workflow.
        await auditTrail.RecordAsync(
            userId, AuditActions.ScoringRuleSetCreated, AuditEntityNames.ScoringRuleSet,
            created.Id.ToString(), "Draft", cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<ScoringRuleSetDto>.Ok(created));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<ScoringRuleSetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDraftAsync(
        Guid id,
        [FromBody] UpdateScoringRuleSetRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<ScoringRuleSetDto>.Fail("Token has no user identifier."));
        }

        var updated = await service.UpdateDraftAsync(id, request, userId, cancellationToken);
        if (updated is null)
        {
            return NotFound(ApiResponse<ScoringRuleSetDto>.Fail("Scoring rule set not found."));
        }

        await auditTrail.RecordAsync(
            userId, AuditActions.ScoringRuleSetUpdated, AuditEntityNames.ScoringRuleSet,
            updated.Id.ToString(), "Draft", cancellationToken);

        return Ok(ApiResponse<ScoringRuleSetDto>.Ok(updated));
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Roles = AppRoles.Auditor)]
    [ProducesResponseType(typeof(ApiResponse<ScoringRuleSetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReviewAsync(
        Guid id,
        [FromBody] ReviewScoringRuleSetRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<ScoringRuleSetDto>.Fail("Token has no user identifier."));
        }

        var reviewed = await service.ReviewAsync(id, request, userId, cancellationToken);
        if (reviewed is null)
        {
            return NotFound(ApiResponse<ScoringRuleSetDto>.Fail("Scoring rule set not found."));
        }

        await auditTrail.RecordAsync(
            userId, AuditActions.ScoringRuleSetReviewed, AuditEntityNames.ScoringRuleSet,
            reviewed.Id.ToString(), reviewed.ReviewOutcome, cancellationToken);

        return Ok(ApiResponse<ScoringRuleSetDto>.Ok(reviewed));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<ScoringRuleSetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<ScoringRuleSetDto>.Fail("Token has no user identifier."));
        }

        var approved = await service.ApproveAsync(id, userId, cancellationToken);
        if (approved is null)
        {
            return NotFound(ApiResponse<ScoringRuleSetDto>.Fail("Scoring rule set not found."));
        }

        await auditTrail.RecordAsync(
            userId, AuditActions.ScoringRuleSetApproved, AuditEntityNames.ScoringRuleSet,
            approved.Id.ToString(), "Approved", cancellationToken);

        return Ok(ApiResponse<ScoringRuleSetDto>.Ok(approved));
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<ScoringRuleSetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateAsync(
        Guid id,
        [FromBody] ActivateScoringRuleSetRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<ScoringRuleSetDto>.Fail("Token has no user identifier."));
        }

        var activated = await service.ActivateAsync(
            id,
            userId,
            request.ConfirmActivation == true,
            cancellationToken);

        if (activated is null)
        {
            return NotFound(ApiResponse<ScoringRuleSetDto>.Fail("Scoring rule set not found."));
        }

        await auditTrail.RecordAsync(
            userId, AuditActions.ScoringRuleSetActivated, AuditEntityNames.ScoringRuleSet,
            activated.Id.ToString(), "Active", cancellationToken);

        return Ok(ApiResponse<ScoringRuleSetDto>.Ok(activated));
    }

    [HttpGet("active")]
    [ProducesResponseType(typeof(ApiResponse<ScoringRuleSetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetActiveAsync(CancellationToken cancellationToken)
    {
        var active = await service.GetActiveAsync(cancellationToken);
        if (active is null)
        {
            return NotFound(ApiResponse<ScoringRuleSetDto>.Fail("No active scoring rule set."));
        }

        return Ok(ApiResponse<ScoringRuleSetDto>.Ok(active));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ScoringRuleSetDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken)
    {
        var all = await service.ListAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ScoringRuleSetDto>>.Ok(all));
    }

    private string? GetUserId() =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? User.FindFirst("nameid")?.Value;
}
