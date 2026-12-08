using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Module5;

/// <summary>One channel preference for one notification type. In-app is always kept.</summary>
public sealed record NotificationPreferenceDto(string Type, bool EmailEnabled, bool InAppEnabled = true);

public sealed class NotificationPreferenceItem
{
    [Required, MaxLength(50)] public string Type { get; set; } = string.Empty;
    public bool EmailEnabled { get; set; }
}

public sealed class UpdateNotificationPreferencesRequest
{
    [Required, MinLength(1)]
    public List<NotificationPreferenceItem> Preferences { get; set; } = [];
}

/// <summary>
/// Reads and updates the signed-in user's own preferences. The user id always comes from the
/// access token; no operation accepts another user's id.
/// </summary>
public interface INotificationPreferenceService
{
    Task<IReadOnlyList<NotificationPreferenceDto>> GetAsync(string userId, CancellationToken ct = default);

    Task<IReadOnlyList<NotificationPreferenceDto>> UpdateAsync(
        string userId,
        UpdateNotificationPreferencesRequest request,
        CancellationToken ct = default);
}
