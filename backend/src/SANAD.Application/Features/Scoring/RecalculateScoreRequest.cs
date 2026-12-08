using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Scoring;

public sealed class RecalculateScoreRequest
{
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Reason { get; init; } = string.Empty;
}
