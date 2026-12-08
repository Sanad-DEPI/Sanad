namespace SANAD.Domain.Constants;

/// <summary>
/// The only role names used by SANAD. Role checks and seeding must use these constants.
/// </summary>
public static class AppRoles
{
    public const string Beneficiary = "Beneficiary";
    public const string Donor = "Donor";
    public const string SuperAdmin = "SuperAdmin";
    public const string Manager = "Manager";
    public const string DocumentReviewer = "DocumentReviewer";
    public const string FieldOfficer = "FieldOfficer";
    public const string PayoutAuditor = "PayoutAuditor";
    public const string Treasurer = "Treasurer";

    /// <summary>
    /// Generic Auditor: reviews scoring rule sets and reads audit logs.
    /// It is deliberately not the same role as <see cref="PayoutAuditor"/> and holds no
    /// payout, financial, document, or family-identity permission.
    /// </summary>
    public const string Auditor = "Auditor";

    public static readonly string[] PublicRegistration = [Beneficiary, Donor];

    public static readonly string[] StaffAdministration =
    [
        Manager,
        DocumentReviewer,
        FieldOfficer,
        PayoutAuditor,
        Treasurer,
        Auditor
    ];

    public static readonly string[] All =
    [
        Beneficiary,
        Donor,
        SuperAdmin,
        Manager,
        DocumentReviewer,
        FieldOfficer,
        PayoutAuditor,
        Treasurer,
        Auditor
    ];

    /// <summary>Roles that may read the audit log (approved: Manager and Auditor).</summary>
    public static readonly string[] AuditLogReaders = [Manager, Auditor];
}
