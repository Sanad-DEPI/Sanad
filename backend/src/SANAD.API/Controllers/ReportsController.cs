using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Reports;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

/// <summary>
/// Manager admin dashboard reporting: persisted-data summaries only.
/// PDF generation, downloads, and exports are out of scope for this version.
/// The Manager role is enforced here on the server, not only by hiding navigation.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize(Roles = AppRoles.Manager)]
public sealed class ReportsController(IDashboardReportService dashboardReport) : ControllerBase
{
    /// <summary>
    /// Returns the Manager dashboard: case and family counts, donations and refunds, fund
    /// allocation, payouts, specific-need funding, documents, notifications, audit activity, and
    /// the operational work that needs attention. Every value is aggregated from persisted data.
    /// </summary>
    /// <remarks>
    /// The optional period uses UTC. <c>from</c> is inclusive and <c>to</c> is exclusive; omit both
    /// for the overall summary. The period filters each record by its own creation timestamp, and
    /// cases use their submission time. Counts describe the current status of the records inside the
    /// period. A start that is not earlier than the end returns 400. Unauthenticated requests
    /// return 401 and a user without the Manager role returns 403. This endpoint creates no file.
    /// </remarks>
    /// <param name="from">Inclusive UTC start of the period. Optional.</param>
    /// <param name="to">Exclusive UTC end of the period. Optional.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DashboardSummaryDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDashboardAsync(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        if (from.HasValue && to.HasValue && from.Value >= to.Value)
        {
            return BadRequest(ApiResponse<DashboardSummaryDto>.Fail(
                "The start of the period must be earlier than its end."));
        }

        var summary = await dashboardReport.GetSummaryAsync(from, to, cancellationToken);
        return Ok(ApiResponse<DashboardSummaryDto>.Ok(summary));
    }
}
