using System.ComponentModel.DataAnnotations;
using SANAD.Domain.Constants;

namespace SANAD.Application.Features.ScoringRules;

/// <summary>
/// The generic Auditor's review of a Draft rule set. Both the outcome and the comments are
/// mandatory: the approved governance workflow requires the review to be recorded, and the
/// Manager must be able to read what was reviewed before approving.
/// </summary>
public sealed class ReviewScoringRuleSetRequest
{
    /// <summary><see cref="ScoringReviewOutcome.Approved"/> or <see cref="ScoringReviewOutcome.Rejected"/>.</summary>
    [Required, MaxLength(20)]
    public string Outcome { get; init; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Comments { get; init; } = string.Empty;
}
