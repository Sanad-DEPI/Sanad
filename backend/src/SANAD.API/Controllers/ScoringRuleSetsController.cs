using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Audit;
using SANAD.Application.Features.ScoringRules;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

/// <summary>
/// Scoring rule sets under the approved governance workflow: Manager creates/edits a Draft, and
/// Auditor review activates it when the outcome is Approved.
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

        if (reviewed.IsActive)
        {
            await auditTrail.RecordAsync(
                userId, AuditActions.ScoringRuleSetActivated, AuditEntityNames.ScoringRuleSet,
                reviewed.Id.ToString(), "Active", cancellationToken);
        }

        return Ok(ApiResponse<ScoringRuleSetDto>.Ok(reviewed));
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
