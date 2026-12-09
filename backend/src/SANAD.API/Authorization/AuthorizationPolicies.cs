namespace SANAD.API.Authorization;

public static class AuthorizationPolicies
{
    public const string StaffAdministration = "StaffAdministration";

    public const string CompletedBeneficiaryOnboarding = "CompletedBeneficiaryOnboarding";

    /// <summary>
    /// Audit log read access. Approved for Manager and Auditor only; it grants no other permission.
    /// </summary>
    public const string AuditLogAccess = "AuditLogAccess";
}
