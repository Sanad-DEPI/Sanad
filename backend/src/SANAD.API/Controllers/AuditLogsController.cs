using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.API.Authorization;
using SANAD.Application.Common;
using SANAD.Application.Features.Module5;

namespace SANAD.API.Controllers;

/// <summary>
/// Read-only audit log access. Authorized by the AuditLogAccess policy (Manager and Auditor only),
/// so the Auditor does not inherit any other Manager permission. Records are append-only; there is
/// no write, update, or delete endpoint.
/// </summary>
[ApiController]
[Route("api/admin/audit-logs")]
[Authorize(Policy = AuthorizationPolicies.AuditLogAccess)]
public sealed class AuditLogsController(IAuditLogService auditLogs) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AuditLogDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> QueryAsync(
        [FromQuery] string? entityName = null,
        [FromQuery] string? entityId = null,
        [FromQuery] string? action = null,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        [FromQuery] int take = 50,
        [FromQuery] int skip = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var rows = await auditLogs.QueryAsync(
                new AuditLogQuery(entityName, entityId, action, fromUtc, toUtc, take, skip),
                cancellationToken);

            return Ok(ApiResponse<IReadOnlyList<AuditLogDto>>.Ok(rows));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<IReadOnlyList<AuditLogDto>>.Fail(ex.Message));
        }
    }
}
