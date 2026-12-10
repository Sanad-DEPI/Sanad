namespace SANAD.Domain.Constants;

public static class DonationCategoryNames
{
    public const string General = "General";
    public const string Food = "Food";
    public const string Health = "Health";
    public const string Education = "Education";
    public const string Clothing = "Clothing";
    public const string Housing = "Housing";
    public const string EmergencyRelief = "EmergencyRelief";
    public const string OrphanSupport = "OrphanSupport";

    public static readonly string[] All =
    [
        General, Food, Health, Education, Clothing, Housing, EmergencyRelief, OrphanSupport
    ];
}
