using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.API.Authorization;
using SANAD.Application.Common;
using SANAD.Application.Features.Audit;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Module5;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

[ApiController]
[Route("api/cases")]
public sealed class CasesController(
    ICaseService caseService,
    IAuditTrail auditTrail,
    IBusinessNotificationPublisher? notifications = null) : ControllerBase
{
    private const string StaffCaseRoles =
        $"{AppRoles.Manager},{AppRoles.DocumentReviewer},{AppRoles.FieldOfficer}";

    private const string SurveyEditorRoles =
        $"{AppRoles.Beneficiary},{AppRoles.FieldOfficer}";

    /// <summary>
    /// Creates a Draft case with its complete survey for the authenticated Beneficiary's family.
    /// Only one active case per family is allowed.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Beneficiary, Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCaseAsync(
        [FromBody] CreateCaseRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<CaseDto>.Fail("Token has no valid user identifier."));
        }

        var result = await caseService.CreateCaseAsync(userId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return BadRequest(result);
        }

        await AuditAsync(userId, AuditActions.CaseCreated, result.Data!.Id, null, cancellationToken);
        return Created($"/api/cases/{result.Data.Id}", result);
    }

    /// <summary>
    /// Gets all cases belonging to the authenticated Beneficiary's family.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.Beneficiary, Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CaseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCasesAsync(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<IReadOnlyList<CaseDto>>.Fail("Token has no valid user identifier."));
        }

        return Ok(await caseService.GetMyCasesAsync(userId, cancellationToken));
    }

    /// <summary>
    /// Gets a role-projected staff case queue. No case identity data is returned to Field Officer.
    /// Document Reviewer receives verification cases without survey data.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = StaffCaseRoles)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CaseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCasesAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<IReadOnlyList<CaseDto>>.Fail("Token has no valid user identifier."));
        }

        return Ok(await caseService.GetAllCasesAsync(userId, GetRoles(), page, pageSize, cancellationToken));
    }

    /// <summary>
    /// Gets one case. The response is restricted to fields approved for the caller's role.
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Beneficiary},{StaffCaseRoles}", Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCaseAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<CaseDto>.Fail("Token has no valid user identifier."));
        }

        var result = await caseService.GetCaseByIdAsync(id, userId, GetRoles(), cancellationToken);
        return CaseResult(result);
    }

    /// <summary>
    /// Submits a Draft case for review after the complete survey has been supplied.
    /// </summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = AppRoles.Beneficiary, Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitCaseAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<CaseDto>.Fail("Token has no valid user identifier."));
        }

        var result = await caseService.SubmitCaseAsync(id, userId, cancellationToken);
        if (result.Succeeded)
        {
            await AuditAsync(userId, AuditActions.CaseSubmitted, id, null, cancellationToken);
            await NotifyStatusAsync(result);
        }

        return CaseResult(result);
    }

    /// <summary>
    /// Updates the survey. Beneficiary may edit Draft; Field Officer may edit PendingReview
    /// before the field assessment is approved.
    /// </summary>
    [HttpPut("{id:guid}/survey")]
    [Authorize(Roles = SurveyEditorRoles, Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSurveyAsync(
        [FromRoute] Guid id,
        [FromBody] UpdateCaseSurveyRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<CaseDto>.Fail("Token has no valid user identifier."));
        }

        var result = await caseService.UpdateSurveyAsync(id, userId, GetRoles(), request, cancellationToken);
        if (result.Succeeded)
        {
            await AuditAsync(userId, AuditActions.CaseSurveyUpdated, id, null, cancellationToken);
        }

        return CaseResult(result);
    }

    /// <summary>
    /// Records one of the ordered case approval decisions. The service verifies the actor's role,
    /// step order, and predecessor approvals.
    /// </summary>
    [HttpPost("{id:guid}/approvals")]
    [Authorize(Roles = StaffCaseRoles, Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecordApprovalAsync(
        [FromRoute] Guid id,
        [FromBody] CaseApprovalRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<CaseDto>.Fail("Token has no valid user identifier."));
        }

        var decisionRequest = new CaseDecisionRequest { Comment = request.Comment };
        var result = await caseService.RecordApprovalAsync(
            id,
            userId,
            GetRoles(),
            request.Step,
            request.Decision,
            decisionRequest,
            cancellationToken);

        if (result.Succeeded)
        {
            // The outcome captures the step and decision (approved/rejected), never the comment text.
            await AuditAsync(
                userId,
                AuditActions.CaseApprovalRecorded,
                id,
                $"{request.Step}:{request.Decision}",
                cancellationToken);
            await NotifyStatusAsync(result);
        }

        return CaseResult(result);
    }

    /// <summary>
    /// Returns a Rejected case to Draft so the Beneficiary can correct and resubmit the same case.
    /// </summary>
    [HttpPost("{id:guid}/return-to-draft")]
    [Authorize(Roles = AppRoles.Beneficiary, Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReturnToDraftAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<CaseDto>.Fail("Token has no valid user identifier."));
        }

        var result = await caseService.ReturnToDraftAsync(id, userId, cancellationToken);
        if (result.Succeeded)
        {
            await AuditAsync(userId, AuditActions.CaseReturnedToDraft, id, null, cancellationToken);
            await NotifyStatusAsync(result);
        }

        return CaseResult(result);
    }

    /// <summary>
    /// Withdraws a submitted case before payout. Withdrawn cases cannot be reopened.
    /// </summary>
    [HttpPost("{id:guid}/withdraw")]
    [Authorize(Roles = AppRoles.Beneficiary, Policy = AuthorizationPolicies.CompletedBeneficiaryOnboarding)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<CaseDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> WithdrawCaseAsync(
        [FromRoute] Guid id,
        [FromBody] CaseDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<CaseDto>.Fail("Token has no valid user identifier."));
        }

        var result = await caseService.WithdrawCaseAsync(id, userId, request, cancellationToken);
        if (result.Succeeded)
        {
            await AuditAsync(userId, AuditActions.CaseWithdrawn, id, null, cancellationToken);
            await NotifyStatusAsync(result);
        }

        return CaseResult(result);
    }

    private Task NotifyStatusAsync(ApiResponse<CaseDto> result) =>
        notifications is null || result.Data is null
            ? Task.CompletedTask
            : notifications.CaseStatusChangedAsync(result.Data.Id, result.Data.Status);

    private Task AuditAsync(
        string actorId,
        string action,
        Guid caseId,
        string? outcome,
        CancellationToken cancellationToken) =>
        auditTrail.RecordAsync(
            actorId,
            action,
            AuditEntityNames.Case,
            caseId.ToString(),
            outcome,
            cancellationToken);

    private IActionResult CaseResult(ApiResponse<CaseDto> result)
    {
        if (result.Succeeded)
        {
            return Ok(result);
        }

        if (result.Message?.Contains("not authorized", StringComparison.OrdinalIgnoreCase) == true)
        {
            return StatusCode(StatusCodes.Status403Forbidden, result);
        }

        if (result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true)
        {
            return NotFound(result);
        }

        return BadRequest(result);
    }

    private string? GetUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? User.FindFirst("nameid")?.Value;
    }

    private IReadOnlyList<string> GetRoles() =>
        User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).Distinct().ToList();
}
