namespace SANAD.Domain.Constants;

public static class EligibilityRecommendation
{
    public const string RecommendedEligible = "RecommendedEligible";
    public const string RecommendedNotEligible = "RecommendedNotEligible";
    public const string RequiresReview = "RequiresReview";

    public static readonly string[] All =
    [
        RecommendedEligible,
        RecommendedNotEligible,
        RequiresReview
    ];
}
