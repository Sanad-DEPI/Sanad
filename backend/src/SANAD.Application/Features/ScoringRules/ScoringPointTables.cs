using System.Text.Json;
using SANAD.Domain.Constants;
using SANAD.Domain.Scoring;

namespace SANAD.Application.Features.ScoringRules;

public sealed record ScoringPointTables
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public FinancialScoreRules Financial { get; init; } = FinancialScoreRules.Default;
    public SocialScoreRules Social { get; init; } = SocialScoreRules.Default;
    public HealthScoreRules Health { get; init; } = HealthScoreRules.Default;
    public EducationScoreRules Education { get; init; } = EducationScoreRules.Default;

    public static ScoringPointTables Parse(string json)
    {
        try
        {
            var tables = JsonSerializer.Deserialize<ScoringPointTables>(json, JsonOptions)
                ?? throw new ArgumentException("Point tables must be a JSON object.", nameof(json));
            if (tables.Financial is null ||
                tables.Social is null ||
                tables.Health is null ||
                tables.Education is null)
            {
                throw new ArgumentException("Point tables cannot contain null sections.", nameof(json));
            }

            return tables with
            {
                Financial = tables.Financial with
                {
                    HousingPoints = CaseInsensitive(tables.Financial.HousingPoints)
                },
                Social = tables.Social with
                {
                    ProviderStatusPoints = CaseInsensitive(tables.Social.ProviderStatusPoints)
                },
                Health = tables.Health with
                {
                    DisabilityPoints = CaseInsensitive(tables.Health.DisabilityPoints)
                },
                Education = tables.Education with
                {
                    HomePoints = CaseInsensitive(tables.Education.HomePoints)
                }
            };
        }
        catch (JsonException)
        {
            throw new ArgumentException("Point tables must be valid JSON.", nameof(json));
        }
    }

    public void Validate()
    {
        ValidateWeights(Financial.IncomeWeight, Financial.HousingWeight, "financial");
        ValidateWeights(Education.EducationWeight, Education.HomeWeight, "education");

        ValidatePoints(Financial.HousingPoints, HousingType.All, "financial housing");
        ValidatePoints(Social.ProviderStatusPoints, null, "social provider");
        ValidatePoints(Health.DisabilityPoints, DisabilitySeverity.All, "health disability");
        ValidatePoints(Education.HomePoints, HomeCondition.All, "education home");

        ValidatePoint(Social.OtherProviderPoints, "social other-provider");
        ValidatePoint(Social.PointsPerExtraMember, "social points per extra member");
        ValidatePoint(Social.FamilySizeMaxPoints, "social family-size maximum");
        ValidatePoint(Social.PointsPerChildUnderSix, "social points per child");
        ValidatePoint(Social.ChildrenMaxPoints, "social children maximum");
        ValidatePoint(Health.ChronicIllnessPointsPerCase, "health chronic-illness points");
        ValidatePoint(Health.ChronicIllnessMaxPoints, "health chronic-illness maximum");
        ValidatePoint(Health.MedicalBurdenMaxPoints, "health medical-burden maximum");

        if (Social.FreeFamilyMembers < 0)
        {
            throw new ArgumentException("The free family-member count cannot be negative.");
        }
    }

    private static void ValidateWeights(decimal first, decimal second, string name)
    {
        if (first < 0m || second < 0m || first > 1m || second > 1m || first + second != 1m)
        {
            throw new ArgumentException($"The {name} sub-score weights must be between 0 and 1 and sum to 1.");
        }
    }

    private static void ValidatePoints(
        IReadOnlyDictionary<string, decimal>? points,
        IEnumerable<string>? requiredKeys,
        string name)
    {
        if (points is null || points.Count == 0)
        {
            throw new ArgumentException($"The {name} point table cannot be empty.");
        }

        foreach (var value in points.Values)
        {
            ValidatePoint(value, name);
        }

        if (requiredKeys is not null &&
            requiredKeys.Any(key => !points.ContainsKey(key)))
        {
            throw new ArgumentException($"The {name} point table must include every supported value.");
        }
    }

    private static void ValidatePoint(decimal value, string name)
    {
        if (value is < 0m or > 100m)
        {
            throw new ArgumentException($"Every {name} point value must be between 0 and 100.");
        }
    }

    private static IReadOnlyDictionary<string, decimal> CaseInsensitive(
        IReadOnlyDictionary<string, decimal>? points)
    {
        if (points is null)
        {
            throw new ArgumentException("Point tables cannot contain null tables.");
        }

        return new Dictionary<string, decimal>(points, StringComparer.OrdinalIgnoreCase);
    }
}
