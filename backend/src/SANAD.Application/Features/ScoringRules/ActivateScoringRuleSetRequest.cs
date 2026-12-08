using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.ScoringRules;

public sealed class ActivateScoringRuleSetRequest
{
    [Required]
    public bool? ConfirmActivation { get; init; }
}
