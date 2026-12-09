namespace SANAD.Application.Features.ScoringRules;

/// <summary>
/// Edits a rule set that is still in Draft (never approved, never activated). Changing the
/// configuration clears any earlier review and approval, so the changed version must be
/// reviewed by the Auditor and approved by the Manager again.
/// </summary>
public sealed class UpdateScoringRuleSetRequest : CreateScoringRuleSetRequest
{
}
