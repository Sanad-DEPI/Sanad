using SANAD.Domain.Constants;

namespace SANAD.Seed;

/// <summary>
/// The single list of demo accounts. The seeder creates exactly these accounts
/// and <see cref="DemoAccountsFile"/> renders DEMO_ACCOUNTS.md from the same
/// list, so the committed file cannot go out of date.
///
/// Passwords are fixed on purpose (team-approved exception to FR-AUTH-8 for
/// local demo accounts only). Never use them on a deployed system.
/// </summary>
public static class DemoAccounts
{
    public const string SuperAdminPassword = "SuperAdmin@2026";
    public const string ManagerPassword = "Manager@2026";
    public const string DocumentReviewerPassword = "DocumentReviewer@2026";
    public const string FieldOfficerPassword = "FieldOfficer@2026";
    public const string PayoutAuditorPassword = "PayoutAuditor@2026";
    public const string TreasurerPassword = "Treasurer@2026";
    public const string AuditorPassword = "Auditor@2026";
    public const string DonorPassword = "Donor@2026";
    public const string BeneficiaryPassword = "Beneficiary@2026";

    public sealed record Account(
        string Email,
        string Password,
        string Role,
        string Demonstrates,
        string? ScenarioCode = null);

    private static Account Staff(string localPart, string password, string role, string demonstrates) =>
        new($"{localPart}@sanad.com", password, role, demonstrates);

    public static readonly IReadOnlyList<Account> StaffAndDonors =
    [
        Staff("superadmin", SuperAdminPassword, AppRoles.SuperAdmin,
            "Creates staff accounts, changes roles, deactivates accounts."),
        Staff("manager", ManagerPassword, AppRoles.Manager,
            "Eligibility decisions and overrides, pauses families, creates/authorizes payouts, requests purchases, refunds, dashboard."),
        Staff("manager2", ManagerPassword, AppRoles.Manager,
            "Second Manager account (a user cannot decide two steps on one case/payout)."),
        Staff("reviewer", DocumentReviewerPassword, AppRoles.DocumentReviewer,
            "Verifies/rejects documents, records partial assistance."),
        Staff("reviewer2", DocumentReviewerPassword, AppRoles.DocumentReviewer,
            "Second DocumentReviewer account (two-step rule)."),
        Staff("officer", FieldOfficerPassword, AppRoles.FieldOfficer,
            "Field assessment without identity data, adds specific needs."),
        Staff("officer2", FieldOfficerPassword, AppRoles.FieldOfficer,
            "Second FieldOfficer account (two-step rule)."),
        Staff("payout.auditor", PayoutAuditorPassword, AppRoles.PayoutAuditor,
            "Approves or returns payouts."),
        Staff("payout.auditor2", PayoutAuditorPassword, AppRoles.PayoutAuditor,
            "Second PayoutAuditor account (two-step rule)."),
        Staff("treasurer", TreasurerPassword, AppRoles.Treasurer,
            "Executes, fails and retries payouts; completes purchases."),
        Staff("treasurer2", TreasurerPassword, AppRoles.Treasurer,
            "Second Treasurer account (two-step rule)."),
        Staff("auditor", AuditorPassword, AppRoles.Auditor,
            "Reviews scoring rule sets, reads the audit log."),
        Staff("auditor2", AuditorPassword, AppRoles.Auditor,
            "Second Auditor account (two-step rule)."),
        Staff("donor1", DonorPassword, AppRoles.Donor,
            "Donates by category, donation history and receipts."),
        Staff("donor2", DonorPassword, AppRoles.Donor,
            "Donates by category, donation history and receipts."),
        Staff("donor3", DonorPassword, AppRoles.Donor,
            "Donates by category, donation history and receipts."),
        Staff("donor4", DonorPassword, AppRoles.Donor,
            "Donates by category, donation history and receipts."),
    ];

    /// <summary>One beneficiary account per family scenario (C01–C28 plus extras).</summary>
    public static IReadOnlyList<Account> Beneficiaries(IEnumerable<ScenarioFamily> families) =>
        families
            .Select(family => new Account(
                family.Email,
                BeneficiaryPassword,
                AppRoles.Beneficiary,
                $"Family scenario {family.ScenarioCode} ({family.Description}).",
                family.ScenarioCode))
            .ToList();

    public static Account? Find(string email) =>
        StaffAndDonors.FirstOrDefault(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));

    public static Account Staff(string email) =>
        StaffAndDonors.First(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));
}

/// <summary>A fictional Egyptian family used by one scenario.</summary>
public sealed record ScenarioFamily(
    string ScenarioCode,
    string Email,
    string Description,
    string HeadFullName,
    string Address,
    string Phone,
    string Governorate,
    IReadOnlyList<ScenarioMember> Members,
    SANAD.Application.Features.Cases.CaseSurveyRequest Survey);

public sealed record ScenarioMember(
    string FullName,
    DateOnly BirthDate,
    string Gender,
    string Relation,
    bool IsProvider,
    bool IsHouseholdHead,
    bool Adult);
