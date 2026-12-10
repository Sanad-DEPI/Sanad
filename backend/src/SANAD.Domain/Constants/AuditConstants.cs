namespace SANAD.Domain.Constants;

/// <summary>
/// Stable audit action identifiers. Values are persisted in AUDITLOG.Action, so they must not
/// be renamed once records exist. Only actions that describe what happened are listed here;
/// no sensitive value (National ID, password, token, document content) is ever part of an action.
/// </summary>
public static class AuditActions
{
    // Module 1: cases and families.
    public const string CaseCreated = "CaseCreated";
    public const string CaseSubmitted = "CaseSubmitted";
    public const string CaseSurveyUpdated = "CaseSurveyUpdated";
    public const string CaseReturnedToDraft = "CaseReturnedToDraft";
    public const string CaseApprovalRecorded = "CaseApprovalRecorded";
    public const string CaseWithdrawn = "CaseWithdrawn";
    public const string FamilyIdentityViewed = "FamilyIdentityViewed";
    public const string FamilyDeactivated = "FamilyDeactivated";
    public const string FamilyReactivated = "FamilyReactivated";

    // Module 2: documents, needs, and scoring rules.
    public const string DocumentUploaded = "DocumentUploaded";
    public const string DocumentDeleted = "DocumentDeleted";
    public const string DocumentVerified = "DocumentVerified";
    public const string DocumentRejected = "DocumentRejected";
    public const string DocumentMetadataViewed = "DocumentMetadataViewed";
    public const string DocumentFileDownloaded = "DocumentFileDownloaded";
    public const string ScoringRuleSetCreated = "ScoringRuleSetCreated";
    public const string ScoringRuleSetUpdated = "ScoringRuleSetUpdated";
    public const string ScoringRuleSetReviewed = "ScoringRuleSetReviewed";
    public const string ScoringRuleSetApproved = "ScoringRuleSetApproved";
    public const string ScoringRuleSetActivated = "ScoringRuleSetActivated";

    // Module 3: donations and payments.
    public const string DonationCreated = "DonationCreated";
    public const string DonationRefundRequested = "DonationRefundRequested";
    public const string DonationRefundResolved = "DonationRefundResolved";

    // Module 4: allocations, need purchases, and payouts.
    public const string AllocationRunCompleted = "AllocationRunCompleted";
    public const string NeedPurchaseRequested = "NeedPurchaseRequested";
    public const string NeedPurchaseCompleted = "NeedPurchaseCompleted";
    public const string PayoutCreated = "PayoutCreated";
    public const string PayoutAuthorized = "PayoutAuthorized";
    public const string PayoutAuditApproved = "PayoutAuditApproved";
    public const string PayoutAuditReturned = "PayoutAuditReturned";
    public const string PayoutExecuted = "PayoutExecuted";
    public const string PayoutFailed = "PayoutFailed";
    public const string PayoutRetried = "PayoutRetried";
    public const string PayoutClosureReconciled = "PayoutClosureReconciled";
    public const string AllocationReleaseRetried = "AllocationReleaseRetried";

    // Identity: staff administration (FR-ROLE-12).
    public const string StaffAccountCreated = "StaffAccountCreated";
    public const string StaffRoleChanged = "StaffRoleChanged";
    public const string StaffActivated = "StaffActivated";
    public const string StaffDeactivated = "StaffDeactivated";
}

/// <summary>
/// Controlled entity-type identifiers stored in AUDITLOG.EntityName.
/// </summary>
public static class AuditEntityNames
{
    public const string Case = "Case";
    public const string CaseApproval = "CaseApproval";
    public const string Family = "Family";
    public const string Document = "Document";
    public const string SpecificNeed = "SpecificNeed";
    public const string ScoringRuleSet = "ScoringRuleSet";
    public const string Donation = "Donation";
    public const string DonationAllocation = "DonationAllocation";
    public const string SpecificNeedPurchase = "SpecificNeedPurchase";
    public const string Payout = "Payout";
    public const string IdentityUser = "IdentityUser";
}

/// <summary>
/// Audit review outcomes for a scoring rule set.
/// </summary>
public static class ScoringReviewOutcome
{
    /// <summary>The Auditor reviewed the rule set and it may go to the Manager for approval.</summary>
    public const string Approved = "Approved";

    /// <summary>The Auditor rejected the rule set; it cannot be approved or activated as is.</summary>
    public const string Rejected = "Rejected";

    public static readonly string[] All = [Approved, Rejected];
}
