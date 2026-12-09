using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Cases;

public sealed class CaseSurveyRequest
{
    public decimal MonthlyIncome { get; init; }

    public decimal MonthlyRent { get; init; }

    [Range(1, int.MaxValue)]
    public int FamilySize { get; init; }

    [Required]
    [MaxLength(50)]
    public required string HousingType { get; init; }

    [Required]
    [MaxLength(100)]
    public required string ProviderStatus { get; init; }

    public int ChildrenUnder6 { get; init; }

    public int ChronicIllnessCount { get; init; }

    [Required]
    [MaxLength(100)]
    public required string DisabilitySeverity { get; init; }

    public decimal MonthlyMedicalSpend { get; init; }

    public int SchoolAgeChildren { get; init; }

    public int ChildrenInSchool { get; init; }

    [Required]
    [MaxLength(500)]
    public required string HomeCondition { get; init; }

    [Required]
    public bool? NeedsIncomeProof { get; init; }

    [Required]
    public bool? NeedsMedicalProof { get; init; }

    [Required]
    public bool? NeedsHousingProof { get; init; }
}
