using System.ComponentModel.DataAnnotations;
using SANAD.Domain.Constants;

namespace SANAD.Application.Features.ScoringRules;

/// <summary>
/// The Auditor's review of a pending rule set. Both the outcome and comments are mandatory.
/// An Approved outcome activates the version.
/// </summary>
public sealed class ReviewScoringRuleSetRequest
{
    /// <summary><see cref="ScoringReviewOutcome.Approved"/> or <see cref="ScoringReviewOutcome.Rejected"/>.</summary>
    [Required, MaxLength(20)]
    public string Outcome { get; init; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Comments { get; init; } = string.Empty;
}
