namespace SANAD.Domain.Entities;

public sealed class CaseSurvey
{
    public Guid CaseId { get; set; }

    public Case? Case { get; set; }

    public decimal MonthlyIncome { get; set; }

    public decimal MonthlyRent { get; set; }

    public int FamilySize { get; set; }

    public required string HousingType { get; set; }

    public required string ProviderStatus { get; set; }

    public int ChildrenUnder6 { get; set; }

    public int ChronicIllnessCount { get; set; }

    public required string DisabilitySeverity { get; set; }

    public decimal MonthlyMedicalSpend { get; set; }

    public int SchoolAgeChildren { get; set; }

    public int ChildrenInSchool { get; set; }

    public required string HomeCondition { get; set; }

    public bool NeedsIncomeProof { get; set; }

    public bool NeedsMedicalProof { get; set; }

    public bool NeedsHousingProof { get; set; }
}
