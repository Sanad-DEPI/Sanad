namespace SANAD.Application.Features.Cases;

public sealed class CaseSurveyDto
{
    public Guid CaseId { get; init; }

    public decimal MonthlyIncome { get; init; }

    public decimal MonthlyRent { get; init; }

    public int FamilySize { get; init; }

    public required string HousingType { get; init; }

    public required string ProviderStatus { get; init; }

    public int ChildrenUnder6 { get; init; }

    public int ChronicIllnessCount { get; init; }

    public required string DisabilitySeverity { get; init; }

    public decimal MonthlyMedicalSpend { get; init; }

    public int SchoolAgeChildren { get; init; }

    public int ChildrenInSchool { get; init; }

    public required string HomeCondition { get; init; }

    public bool NeedsIncomeProof { get; init; }

    public bool NeedsMedicalProof { get; init; }

    public bool NeedsHousingProof { get; init; }
}
