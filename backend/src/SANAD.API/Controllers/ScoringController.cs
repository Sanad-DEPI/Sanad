using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Scoring;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

/// <summary>
/// Case scoring. Only Manager triggers and reads scoring results (approved scoring decision 19).
/// </summary>
[ApiController]
[Route("api/scoring/cases/{caseId:guid}")]
[Authorize(Roles = AppRoles.Manager)]
public sealed class ScoringController(IScoringService service) : ControllerBase
{
    [HttpPost("calculate")]
    [ProducesResponseType(typeof(ApiResponse<ScoreResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CalculateAsync(
        Guid caseId,
        [FromBody] RecalculateScoreRequest request,
        CancellationToken cancellationToken)
    {
        var actorUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? User.FindFirst("sub")?.Value
                          ?? User.FindFirst("nameid")?.Value;
        if (string.IsNullOrWhiteSpace(actorUserId))
        {
            return Unauthorized(ApiResponse<ScoreResultDto>.Fail("Token has no user identifier."));
        }

        var result = await service.RecalculateAsync(caseId, actorUserId, request.Reason, cancellationToken);
        if (result is null)
        {
            return NotFound(ApiResponse<ScoreResultDto>.Fail("Case not found."));
        }

        return Ok(ApiResponse<ScoreResultDto>.Ok(result));
    }

    [HttpGet("latest")]
    [ProducesResponseType(typeof(ApiResponse<ScoreResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLatestAsync(Guid caseId, CancellationToken cancellationToken)
    {
        var result = await service.GetLatestAsync(caseId, cancellationToken);
        if (result is null)
        {
            return NotFound(ApiResponse<ScoreResultDto>.Fail("No score result for this case."));
        }

        return Ok(ApiResponse<ScoreResultDto>.Ok(result));
    }
}