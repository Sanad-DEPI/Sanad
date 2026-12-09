using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Module5;

namespace SANAD.API.Controllers;

/// <summary>
/// In-app notification inbox. Every operation is scoped to the authenticated user on the server:
/// the recipient filter is applied in the query, so no other user's notification is read or counted.
/// </summary>
[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(
    INotificationOutboxService notifications,
    INotificationPreferenceService preferences) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationOutboxDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMineAsync(
        [FromQuery] string? status = null,
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int take = 50,
        [FromQuery] int skip = 0,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<IReadOnlyList<NotificationOutboxDto>>.Fail("Token has no user identifier."));
        }

        try
        {
            var items = await notifications.GetInboxAsync(
                userId,
                new NotificationInboxQuery(status, unreadOnly, take, skip),
                cancellationToken);

            return Ok(ApiResponse<IReadOnlyList<NotificationOutboxDto>>.Ok(items));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<IReadOnlyList<NotificationOutboxDto>>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Returns the signed-in user's email preferences for every supported notification type.
    /// A type with no saved row is enabled.
    /// </summary>
    [HttpGet("preferences")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationPreferenceDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetPreferencesAsync(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<IReadOnlyList<NotificationPreferenceDto>>.Fail("Token has no user identifier."));
        }

        return Ok(ApiResponse<IReadOnlyList<NotificationPreferenceDto>>.Ok(
            await preferences.GetAsync(userId, cancellationToken)));
    }

    /// <summary>
    /// Replaces the email preference of each supplied type for the signed-in user only. Unknown
    /// types or duplicate types return 400. In-app notifications are always kept.
    /// </summary>
    [HttpPut("preferences")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationPreferenceDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdatePreferencesAsync(
        [FromBody] UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<IReadOnlyList<NotificationPreferenceDto>>.Fail("Token has no user identifier."));
        }

        try
        {
            return Ok(ApiResponse<IReadOnlyList<NotificationPreferenceDto>>.Ok(
                await preferences.UpdateAsync(userId, request, cancellationToken)));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<IReadOnlyList<NotificationPreferenceDto>>.Fail(ex.Message));
        }
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetUnreadCountAsync(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<int>.Fail("Token has no user identifier."));
        }

        return Ok(ApiResponse<int>.Ok(await notifications.GetUnreadCountAsync(userId, cancellationToken)));
    }

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Token has no user identifier."));
        }

        var marked = await notifications.MarkReadAsync(userId, id, cancellationToken);
        // Not-owned and missing are the same answer so ownership cannot be probed.
        return marked
            ? Ok(ApiResponse<object>.Ok(new { id, isRead = true }))
            : NotFound(ApiResponse<object>.Fail("Notification not found."));
    }

    [HttpPost("read-all")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAllReadAsync(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Token has no user identifier."));
        }

        var changed = await notifications.MarkAllReadAsync(userId, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { markedRead = changed }));
    }

    private string? GetCurrentUserId() =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? User.FindFirst("nameid")?.Value;
}
