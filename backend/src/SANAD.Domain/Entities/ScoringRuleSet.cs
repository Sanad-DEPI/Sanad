using SANAD.Domain.Constants;

namespace SANAD.Domain.Entities;

/// <summary>
/// A versioned set of scoring rules: the four weights, the poverty threshold,
/// and the waiting-time settings. Only one rule set is active at a time.
/// Old versions are deactivated, never deleted.
/// </summary>
public sealed class ScoringRuleSet
{
    public Guid Id { get; set; }
    public int Version { get; set; }

    public decimal WeightFinancial { get; set; }
    public decimal WeightSocial { get; set; }
    public decimal WeightHealth { get; set; }
    public decimal WeightEducation { get; set; }

    public decimal PovertyThreshold { get; set; }
    public decimal WaitLambda { get; set; }
    public int WaitMaxDays { get; set; }
    public decimal BaseScoreThreshold { get; set; } = 50m;

    public string PointTablesJson { get; set; } = "{}";

    public bool IsActive { get; set; }

    /// <summary>Generic Auditor who reviewed this version (approved governance workflow).</summary>
    public string? ReviewedById { get; set; }
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Approved or Rejected; null while the version has not been reviewed.</summary>
    public string? ReviewOutcome { get; set; }

    /// <summary>The Auditor's review comments, required with every review outcome.</summary>
    public string? ReviewComments { get; set; }

    public string? ApprovedById { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ActivatedById { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Each weight must be between 0 and 1, and the four weights must sum to exactly 1.00.
    /// </summary>
    public bool HasValidWeights()
    {
        var weights = new[] { WeightFinancial, WeightSocial, WeightHealth, WeightEducation };
        return weights.All(w => w >= 0m && w <= 1m) && weights.Sum() == 1.00m;
    }

    /// <summary>True only when the Auditor accepted this exact version.</summary>
    public bool HasApprovedAuditorReview() =>
        ReviewedAt is not null &&
        string.Equals(ReviewOutcome, ScoringReviewOutcome.Approved, StringComparison.Ordinal);

    /// <summary>Clears review and approval after a Draft edit, so a changed version is re-reviewed.</summary>
    public void ResetReviewAndApproval()
    {
        ReviewedById = null;
        ReviewedAt = null;
        ReviewOutcome = null;
        ReviewComments = null;
        ApprovedById = null;
        ApprovedAt = null;
    }
}