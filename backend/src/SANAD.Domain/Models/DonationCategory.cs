using SANAD.Domain.Constants;

namespace SANAD.Domain.Models;

public sealed class DonationCategory
{
    private DonationCategory()
    {
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    public static DonationCategory Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || !DonationCategoryNames.All.Contains(name))
        {
            throw new ArgumentException("Unknown donation category name.", nameof(name));
        }

        return new DonationCategory
        {
            Id = Guid.NewGuid(),
            Name = name,
            IsActive = true
        };
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
