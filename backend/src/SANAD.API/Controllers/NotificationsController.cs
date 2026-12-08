using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Module5;

namespace SANAD.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(INotificationOutboxService notifications) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationOutboxDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMineAsync(
        [FromQuery] string? status = null,
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<IReadOnlyList<NotificationOutboxDto>>.Fail("Token has no user identifier."));
        }

        try
        {
            var items = await notifications.GetRecentAsync(status, take, cancellationToken);
            var mine = items
                .Where(x => string.Equals(x.UserId, userId, StringComparison.Ordinal))
                .ToArray();

            return Ok(ApiResponse<IReadOnlyList<NotificationOutboxDto>>.Ok(mine));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<IReadOnlyList<NotificationOutboxDto>>.Fail(ex.Message));
        }
    }

    private string? GetCurrentUserId() =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? User.FindFirst("nameid")?.Value;
}
