using SANAD.Application.Features.Families;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;

namespace SANAD.Application.Features.Documents;

public sealed class DocumentReadinessService(
    IFamilyRepository families,
    IDocumentRepository documents,
    TimeProvider timeProvider) : IDocumentReadinessService
{
    public async Task<IReadOnlyList<string>> GetMissingRequirementsAsync(
        Guid caseId,
        Guid familyId,
        CaseSurvey survey,
        bool requireVerified,
        CancellationToken cancellationToken = default)
    {
        var family = await families.GetByIdAsync(familyId, includeMembers: true, cancellationToken);
        if (family is null)
        {
            return ["FamilyProfile"];
        }

        var proofList = await documents.ListByCaseAsync(caseId, cancellationToken);
        var required = new List<(string Type, Guid? FamilyMemberId)>();
        var missing = new List<string>();
        var heads = family.Members.Where(member => member.IsHouseholdHead).ToList();
        if (heads.Count != 1)
        {
            missing.Add("HouseholdHeadMember");
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        foreach (var member in family.Members)
        {
            var documentType = member.BirthDate > today.AddYears(-18)
                ? DocumentType.BirthCert
                : DocumentType.Id;
            required.Add((documentType, member.Id));
        }

        if (survey.NeedsIncomeProof)
        {
            required.Add((DocumentType.Income, null));
        }

        if (survey.NeedsMedicalProof)
        {
            required.Add((DocumentType.Medical, null));
        }

        if (survey.NeedsHousingProof)
        {
            required.Add((DocumentType.Housing, null));
        }

        foreach (var requirement in required)
        {
            var latest = proofList
                .Where(document =>
                    document.Type == requirement.Type &&
                    document.FamilyMemberId == requirement.FamilyMemberId)
                .OrderByDescending(document => document.UploadedAt)
                .ThenByDescending(document => document.Id)
                .FirstOrDefault();

            var isSatisfied = latest is not null &&
                              (requireVerified
                                  ? latest.Status == DocumentStatus.Verified
                                  : latest.Status != DocumentStatus.Rejected);
            if (!isSatisfied)
            {
                var memberSuffix = requirement.FamilyMemberId?.ToString("D");
                missing.Add(memberSuffix is null
                    ? requirement.Type
                    : $"{requirement.Type}:{memberSuffix}");
            }
        }

        return missing;
    }
}
