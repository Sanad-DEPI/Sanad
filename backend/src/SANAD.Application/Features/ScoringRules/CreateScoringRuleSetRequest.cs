using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.ScoringRules;

/// <summary>
/// Request to save a new scoring rule set. Each save creates a new version (requirements FR-SC-8).
/// </summary>
public class CreateScoringRuleSetRequest
{
    [Range(0d, 1d)]
    public decimal WeightFinancial { get; init; }

    [Range(0d, 1d)]
    public decimal WeightSocial { get; init; }

    [Range(0d, 1d)]
    public decimal WeightHealth { get; init; }

    [Range(0d, 1d)]
    public decimal WeightEducation { get; init; }

    /// <summary>Poverty threshold T per person per month.</summary>
    [Range(0.01d, 1000000d)]
    public decimal PovertyThreshold { get; init; }

    /// <summary>Maximum waiting-time boost (lambda). The upper bound matches the column precision.</summary>
    [Range(0d, 9.9999d)]
    public decimal WaitLambda { get; init; }

    /// <summary>Days after which the waiting boost stops growing (Dmax).</summary>
    [Range(1, int.MaxValue)]
    public int WaitMaxDays { get; init; }

    [Range(0d, 100d)]
    public decimal BaseScoreThreshold { get; init; } = 50m;

    /// <summary>Point tables as a JSON object.</summary>
    [Required]
    public string PointTablesJson { get; init; } = string.Empty;
}