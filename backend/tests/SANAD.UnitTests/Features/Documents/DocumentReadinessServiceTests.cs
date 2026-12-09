using SANAD.Application.Features.Documents;
using SANAD.Application.Features.Families;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.UnitTests.Fakes;

namespace SANAD.UnitTests.Features.Documents;

public sealed class DocumentReadinessServiceTests
{
    [Fact]
    public async Task GetMissingRequirements_RequiresMemberProofsAndSelectedHouseholdProofs()
    {
        var family = CreateFamily();
        var documents = new FakeDocumentRepository();
        var adult = family.Members.Single(member => member.IsHouseholdHead);
        await documents.AddAsync(new Document
        {
            Id = Guid.NewGuid(),
            CaseId = CaseId,
            FamilyMemberId = adult.Id,
            Type = DocumentType.Id,
            Status = DocumentStatus.Verified
        });
        var service = new DocumentReadinessService(new FakeFamilyRepository(family), documents, TimeProvider.System);

        var missing = await service.GetMissingRequirementsAsync(
            CaseId,
            family.Id,
            CreateSurvey(needsIncome: true, needsMedical: true),
            requireVerified: true);

        Assert.Contains($"BirthCert:{family.Members.Single(member => !member.IsHouseholdHead).Id:D}", missing);
        Assert.Contains(DocumentType.Income, missing);
        Assert.Contains(DocumentType.Medical, missing);
        Assert.DoesNotContain(DocumentType.Housing, missing);
    }

    [Fact]
    public async Task GetMissingRequirements_RequiresVerifiedStateForReviewApproval()
    {
        var family = CreateFamily();
        var documents = new FakeDocumentRepository();
        foreach (var member in family.Members)
        {
            await documents.AddAsync(new Document
            {
                Id = Guid.NewGuid(),
                CaseId = CaseId,
                FamilyMemberId = member.Id,
                Type = member.IsHouseholdHead ? DocumentType.Id : DocumentType.BirthCert,
                Status = DocumentStatus.Draft
            });
        }

        var service = new DocumentReadinessService(new FakeFamilyRepository(family), documents, TimeProvider.System);

        var missing = await service.GetMissingRequirementsAsync(
            CaseId,
            family.Id,
            CreateSurvey(),
            requireVerified: true);

        Assert.Equal(2, missing.Count);
    }

    private static readonly Guid CaseId = Guid.NewGuid();

    private static Family CreateFamily()
    {
        var family = new Family
        {
            Id = Guid.NewGuid(),
            PrimaryBeneficiaryUserId = "beneficiary",
            HeadFullNameEnc = "head",
            AddressEnc = "address",
            PhoneEnc = "phone",
            Governorate = "governorate"
        };
        family.Members.Add(new FamilyMember
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            FullNameEnc = "adult",
            BirthDate = new DateOnly(1990, 1, 1),
            Gender = "Gender",
            Relation = "Head",
            IsHouseholdHead = true
        });
        family.Members.Add(new FamilyMember
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            FullNameEnc = "minor",
            BirthDate = new DateOnly(2016, 1, 1),
            Gender = "Gender",
            Relation = "Child"
        });
        return family;
    }

    private static CaseSurvey CreateSurvey(bool needsIncome = false, bool needsMedical = false) => new()
    {
        HousingType = "Rented",
        ProviderStatus = "Other",
        DisabilitySeverity = "None",
        HomeCondition = "Good",
        NeedsIncomeProof = needsIncome,
        NeedsMedicalProof = needsMedical
    };

    private sealed class FakeFamilyRepository(Family family) : IFamilyRepository
    {
        public Task<Family?> GetByIdAsync(Guid id, bool includeMembers = true, CancellationToken cancellationToken = default) =>
            Task.FromResult<Family?>(id == family.Id ? family : null);

        public Task<Family?> GetByIdIncludingDeletedAsync(Guid id, bool includeMembers = true, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Family?> GetByBeneficiaryUserIdAsync(string beneficiaryUserId, bool includeMembers = true, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> IsNationalIdHashUniqueAsync(string nationalIdHash, Guid? excludeMemberId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Family>> GetAllActiveAsync(int page, int pageSize, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> CompleteOnboardingAsync(Family family, string beneficiaryUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public void Update(Family family) => throw new NotSupportedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
