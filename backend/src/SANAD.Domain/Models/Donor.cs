using SANAD.Domain.Enums;

namespace SANAD.Domain.Models;

public sealed class Donor
{
    private Donor()
    {
    }

    public Guid Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public PreferredChannel PreferredChannel { get; private set; }
    public bool OptOutNonEssential { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public string? DeletedById { get; private set; }

    public static Donor Create(string userId, PreferredChannel preferredChannel, bool optOutNonEssential = false)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        EnsureChannelDefined(preferredChannel);

        return new Donor
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            PreferredChannel = preferredChannel,
            OptOutNonEssential = optOutNonEssential
        };
    }

    public void UpdatePreferences(PreferredChannel preferredChannel, bool optOutNonEssential)
    {
        EnsureNotDeleted();
        EnsureChannelDefined(preferredChannel);

        PreferredChannel = preferredChannel;
        OptOutNonEssential = optOutNonEssential;
    }

    public void SoftDelete(DateTime deletedAt, string? deletedById)
    {
        EnsureNotDeleted();

        IsDeleted = true;
        DeletedAt = deletedAt;
        DeletedById = deletedById;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("The donor is deleted.");
        }
    }

    private static void EnsureChannelDefined(PreferredChannel preferredChannel)
    {
        if (!Enum.IsDefined(preferredChannel))
        {
            throw new ArgumentOutOfRangeException(nameof(preferredChannel), "Unknown preferred channel.");
        }
    }
}
