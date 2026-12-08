using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.API.Authorization;
using SANAD.Application.Common;
using SANAD.Application.Features.Audit;
using SANAD.Application.Features.Families;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

[ApiController]
[Route("api/families")]
public sealed class FamiliesController(IFamilyService familyService, IAuditTrail auditTrail) : ControllerBase
{
    /// <summary>
    /// Gets the family profile belonging to the authenticated Beneficiary.
    /// </summary>
    [HttpGet("me")]
    [Authorize(
        Roles = AppRoles.Beneficiary,
        Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyFamilyAsync(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<FamilyDto>.Fail("Token has no valid user identifier."));
        }

        var result = await familyService.GetMyFamilyAsync(userId, cancellationToken);
        if (!result.Succeeded)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Registers a family profile for the authenticated Beneficiary account.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Beneficiary)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RegisterFamilyAsync(
        [FromBody] CreateFamilyRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<FamilyDto>.Fail("Token has no valid user identifier."));
        }

        var result = await familyService.RegisterFamilyAsync(userId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return BadRequest(result);
        }

        return Created(
            $"/api/families/{result.Data!.Id}",
            result);
    }

    /// <summary>
    /// Adds a new family member to the authenticated Beneficiary's family.
    /// </summary>
    [HttpPost("me/members")]
    [Authorize(
        Roles = AppRoles.Beneficiary,
        Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<FamilyMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FamilyMemberDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<FamilyMemberDto>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddMemberAsync(
        [FromBody] AddFamilyMemberRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<FamilyMemberDto>.Fail("Token has no valid user identifier."));
        }

        var result = await familyService.AddMemberAsync(userId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Gets a family profile by ID. Allowed for the owning Beneficiary or authorized staff (DocumentReviewer, Manager).
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(
        Roles = $"{AppRoles.Beneficiary},{AppRoles.DocumentReviewer},{AppRoles.Manager}",
        Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<FamilyDto>.Fail("Token has no valid user identifier."));
        }

        var isStaff = User.IsInRole(AppRoles.DocumentReviewer) || User.IsInRole(AppRoles.Manager);
        var result = await familyService.GetFamilyByIdAsync(id, userId, isStaff, cancellationToken);

        if (!result.Succeeded)
        {
            if (result.Message?.Contains("not authorized", StringComparison.OrdinalIgnoreCase) == true)
            {
                return StatusCode(StatusCodes.Status403Forbidden, result);
            }

            return NotFound(result);
        }

        if (isStaff)
        {
            // Sensitive read: staff identity-profile access is audited even though nothing changed.
            await auditTrail.RecordAsync(
                userId,
                AuditActions.FamilyIdentityViewed,
                AuditEntityNames.Family,
                id.ToString(),
                User.IsInRole(AppRoles.Manager) ? AppRoles.Manager : AppRoles.DocumentReviewer,
                cancellationToken);
        }

        return Ok(result);
    }

    private string? GetUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? User.FindFirst("nameid")?.Value;
    }

    // ── Staff / Manager endpoints ────────────────────────────────────────────

    /// <summary>
    /// Returns a paginated list of active family profiles (summaries only — no PII).
    /// Only Manager and DocumentReviewer may access this list.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Manager},{AppRoles.DocumentReviewer}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FamilySummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllFamiliesAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await familyService.GetAllFamiliesAsync(page, pageSize, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Manager-only: deactivates (soft-deletes) a family profile and records a mandatory reason.
    /// </summary>
    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateFamilyAsync(
        [FromRoute] Guid id,
        [FromBody] DeactivateFamilyRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<FamilyDto>.Fail("Token has no valid user identifier."));
        }

        var result = await familyService.DeactivateFamilyAsync(id, userId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
                ? NotFound(result)
                : BadRequest(result);
        }

        // FR-CASE-12 / DR-24: the actor, family id, time, and action are audited. The deactivation
        // reason stays in the family record and is deliberately not copied into the audit values.
        await auditTrail.RecordAsync(
            userId, AuditActions.FamilyDeactivated, AuditEntityNames.Family, id.ToString(), "Deactivated", cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Manager-only: reactivates a previously deactivated family profile.
    /// </summary>
    [HttpPatch("{id:guid}/reactivate")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<FamilyDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReactivateFamilyAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<FamilyDto>.Fail("Token has no valid user identifier."));
        }

        var result = await familyService.ReactivateFamilyAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
                ? NotFound(result)
                : BadRequest(result);
        }

        await auditTrail.RecordAsync(
            userId, AuditActions.FamilyReactivated, AuditEntityNames.Family, id.ToString(), "Reactivated", cancellationToken);

        return Ok(result);
    }
}
