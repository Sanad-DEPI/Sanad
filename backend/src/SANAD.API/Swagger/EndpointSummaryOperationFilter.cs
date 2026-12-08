using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SANAD.API.Swagger;

/// <summary>
/// Supplies the purpose text for endpoints that have no XML summary yet. An XML summary always
/// wins, so this table is the single place to keep the remaining operations described accurately.
/// </summary>
public sealed class EndpointSummaryOperationFilter : IOperationFilter
{
    private static readonly Dictionary<string, string> Summaries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["POST api/allocations/run"] = "Runs allocation for confirmed donations and eligible cases in priority order. Allocation never authorizes or executes a payout.",
        ["GET api/allocations"] = "Lists allocations, newest first, optionally filtered by case.",
        ["GET api/admin/audit-logs"] = "Lists append-only audit entries with entity, action and date filters (Manager and Auditor).",
        ["POST api/auth/login"] = "Signs a user in and issues a short-lived access token and a rotating refresh token.",
        ["POST api/auth/register"] = "Registers a Donor or Beneficiary account. Staff roles are never offered here.",
        ["POST api/auth/refresh"] = "Rotates a refresh token and issues a new access token.",
        ["POST api/auth/logout"] = "Revokes the supplied refresh token.",
        ["GET api/me"] = "Returns the current user, roles and onboarding state.",
        ["POST api/dev/payments/simulate"] = "Simulates a gateway result for a donation owned by the caller. Available only in Development.",
        ["POST api/documents/cases/{caseId}"] = "Uploads one PDF, JPG or PNG proof, up to 5 MB, for a case.",
        ["GET api/documents/cases/{caseId}"] = "Lists the documents of a case for review.",
        ["POST api/documents/{id}/verify"] = "Marks a document verified. Only the Document Reviewer may do this.",
        ["POST api/documents/{id}/reject"] = "Rejects a document with a mandatory reason.",
        ["GET api/documents/{id}/file"] = "Returns a stored document file. Each view is logged and the file is watermarked for the viewer.",
        ["GET api/donation-categories"] = "Lists active donation categories. Guest donations never use a category.",
        ["POST api/donations/{id}/refund"] = "Requests a gateway refund for a succeeded donation and releases only unpaid allocations.",
        ["POST api/donations/{id}/refund/resolve"] = "Records the manual outcome of a refund whose gateway result was uncertain.",
        ["POST api/need-purchases/needs/{needId}"] = "Records a charity purchase against a funded need.",
        ["POST api/need-purchases/{purchaseId}/complete"] = "Marks a recorded need purchase complete.",
        ["GET api/notifications"] = "Returns the signed-in user's inbox. The recipient filter is applied on the server.",
        ["GET api/notifications/unread-count"] = "Returns the signed-in user's unread notification count.",
        ["POST api/notifications/{id}/read"] = "Marks one notification read. A notification owned by another user returns 404.",
        ["POST api/notifications/read-all"] = "Marks every unread notification of the signed-in user read.",
        ["POST api/payments/webhook"] = "Receives a gateway webhook, verifies its HMAC signature and processes it idempotently. A duplicate delivery is accepted without crediting the donation twice.",
        ["POST api/payouts"] = "Requests a payout for a verified case (Manager). Allocation must fund it before authorization.",
        ["GET api/payouts"] = "Lists payouts with their status and approval step.",
        ["GET api/payouts/{id}"] = "Returns one payout with its approval history and reconciliation state.",
        ["POST api/payouts/{id}/authorize"] = "Manager authorizes a requested payout. The amount is locked after audit approval.",
        ["POST api/payouts/{id}/audit/approve"] = "Payout Auditor approves an authorized payout.",
        ["POST api/payouts/{id}/audit/return"] = "Payout Auditor returns a payout to the Manager with a mandatory reason.",
        ["POST api/payouts/{id}/execute"] = "Treasurer executes an audit-approved payout and records the transfer reference.",
        ["POST api/payouts/{id}/fail"] = "Records a failed payout execution with a reason.",
        ["POST api/payouts/{id}/retry"] = "Retries a failed payout without repeating an executed transfer.",
        ["GET api/reports/dashboard"] = "Returns the Manager dashboard summary computed from persisted financial and case data.",
        ["POST api/scoring/cases/{caseId}/calculate"] = "Calculates and persists the case score from verified inputs and the active rule set.",
        ["GET api/scoring/cases/{caseId}/latest"] = "Returns the latest persisted score result of a case.",
        ["POST api/scoring/rule-sets"] = "Creates a Draft scoring rule set (Manager).",
        ["GET api/scoring/rule-sets"] = "Lists scoring rule-set versions and their state.",
        ["PUT api/scoring/rule-sets/{id}"] = "Edits a Draft scoring rule set. Weights must be in [0,1] and sum to 1.00.",
        ["POST api/scoring/rule-sets/{id}/review"] = "Records the Auditor review outcome for a Draft rule set.",
        ["POST api/scoring/rule-sets/{id}/approve"] = "Manager approves an Auditor-reviewed rule set.",
        ["POST api/scoring/rule-sets/{id}/activate"] = "Manager activates an approved rule set. Only one version is active.",
        ["GET api/scoring/rule-sets/active"] = "Returns the active scoring rule set.",
        ["POST api/needs/cases/{caseId}"] = "Creates a specific need with its category and assessed price (Field Officer).",
        ["GET api/needs/cases/{caseId}"] = "Lists all needs of a case with prices and funded amounts. Field Officer only.",
        ["PUT api/needs/{id}/partial-assistance"] = "Records whether partial assistance is suitable for a need and why (Document Reviewer).",
        ["GET api/admin/staff"] = "Lists staff accounts (SuperAdmin policy).",
        ["POST api/admin/staff"] = "Creates a staff account with one approved staff role (SuperAdmin).",
        ["PUT api/admin/staff/{userId}/role"] = "Changes a staff role. SuperAdmin and public roles cannot be assigned.",
        ["PUT api/admin/staff/{userId}/activation"] = "Activates or deactivates a staff account. Deactivated accounts cannot sign in.",
        ["GET api/test/authenticated"] = "Diagnostic endpoint for any authenticated user.",
        ["GET api/test/staff-administration"] = "Diagnostic endpoint for the staff-administration policy.",
        ["GET api/test/manager"] = "Diagnostic endpoint for the Manager policy."
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (!string.IsNullOrWhiteSpace(operation.Summary))
        {
            return;
        }

        var method = context.ApiDescription.HttpMethod ?? string.Empty;
        var relativePath = (context.ApiDescription.RelativePath ?? string.Empty).TrimStart('/');
        var key = $"{method} {relativePath}";

        // An unmapped operation keeps a null summary on purpose so the documentation check fails
        // instead of publishing a placeholder as if it were documentation.
        if (Summaries.TryGetValue(key, out var summary))
        {
            operation.Summary = summary;
        }
    }
}
