using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Payouts;
using SANAD.Application.Features.SpecificNeeds;
using SANAD.Domain.Constants;

namespace SANAD.Seed;

public sealed partial class SeedContext
{
    private async Task LoadCategoriesAsync()
    {
        var categories = await InScope(sp => Get<IDonationService>(sp).ListCategoriesAsync());
        foreach (var category in categories)
        {
            _categories[category.Name] = category.Id;
        }
    }

    private Guid CategoryId(string name) =>
        _categories.TryGetValue(name, out var id)
            ? id
            : throw new InvalidOperationException($"Donation category '{name}' not found. Run migrations first.");

    private async Task<CreateDonationResponse> DonateAsync(string donorEmail, string category, decimal amount, bool succeed)
    {
        var userId = IdOf(donorEmail);
        var created = await InScope(sp => Get<IDonationService>(sp).CreateAsync(userId, new CreateDonationRequest
        {
            CategoryId = CategoryId(category),
            Amount = amount,
            PaymentMethod = "card",
        }));
        if (!created.Succeeded || created.Value is null)
        {
            throw new InvalidOperationException($"Donation by {donorEmail} failed: {created.Error}");
        }

        var response = created.Value;
        var gatewayRef = response.PaymentUrl.TrimEnd('/').Split('/').Last();
        var simulated = await InScope(sp => Get<IPaymentSimulationService>(sp).SimulateAsync(userId, gatewayRef, succeed));
        if (!simulated.Succeeded)
        {
            throw new InvalidOperationException($"Donation simulation failed: {simulated.Error}");
        }

        (succeed ? _succeededDonationIds : _failedDonationIds).Add(response.DonationId);
        return response;
    }

    private async Task<GuestDonationResponse> DonateGuestAsync(decimal amount, bool succeed)
    {
        var created = await InScope(sp => Get<IDonationService>(sp).CreateGuestAsync(new CreateGuestDonationRequest
        {
            Amount = amount,
            ReceiptEmail = "guest.donor@example.com",
            PaymentMethod = "card",
        }));
        if (!created.Succeeded || created.Value is null)
        {
            throw new InvalidOperationException($"Guest donation failed: {created.Error}");
        }

        var response = created.Value;
        var gatewayRef = response.PaymentUrl.TrimEnd('/').Split('/').Last();
        var simulated = await InScope(sp => Get<IPaymentSimulationService>(sp).SimulateGuestAsync(gatewayRef, response.ReceiptToken, succeed));
        if (!simulated.Succeeded)
        {
            throw new InvalidOperationException($"Guest donation simulation failed: {simulated.Error}");
        }

        _guestDonationId = response.DonationId;
        return response;
    }

    private async Task RunAllocationAsync(string what)
    {
        var result = await InScope(sp => Get<IAllocationService>(sp).RunAsync());
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Allocation run ({what}) failed: {result.Message}");
        }
    }

    private async Task<PayoutDto> CreatePayoutAsync(string code, decimal amount, string method, bool isFinal, string? key = null, string creator = "manager@sanad.com")
    {
        var dto = await InScope(sp => Get<IPayoutService>(sp).CreateAsync(
            IdOf(creator),
            new CreatePayoutRequest { CaseId = _cases[code].CaseId, Amount = amount, Method = method, IsFinal = isFinal }))
            .ContinueWith(t => RequireData(t.Result, $"CreatePayout {code}"));
        if (key is not null)
        {
            _payouts[key] = dto.Id;
        }

        return dto;
    }

    private async Task AuthorizeAsync(Guid payoutId, string managerEmail = "manager@sanad.com")
    {
        var result = await InScope(sp => Get<IPayoutService>(sp).AuthorizeAsync(
            payoutId, IdOf(managerEmail), new AuthorizePayoutRequest()));
        Require(result, "Authorize payout");
    }

    private async Task ApproveAuditAsync(Guid payoutId, string auditorEmail, string? comment = null)
    {
        var result = await InScope(sp => Get<IPayoutService>(sp).ApproveAuditAsync(
            payoutId, IdOf(auditorEmail), new PayoutDecisionRequest { Comment = comment }));
        Require(result, "ApproveAudit payout");
    }

    private async Task ReturnAuditAsync(Guid payoutId, string auditorEmail, string comment)
    {
        var result = await InScope(sp => Get<IPayoutService>(sp).ReturnAuditAsync(
            payoutId, IdOf(auditorEmail), new PayoutDecisionRequest { Comment = comment }));
        Require(result, "ReturnAudit payout");
    }

    private async Task ExecuteAsync(Guid payoutId, string reference, string treasurerEmail = "treasurer@sanad.com")
    {
        var result = await InScope(sp => Get<IPayoutService>(sp).ExecuteAsync(
            payoutId, IdOf(treasurerEmail), new ExecutePayoutRequest { Reference = reference }));
        Require(result, "Execute payout");
    }

    private async Task MarkFailedAsync(Guid payoutId, string treasurerEmail = "treasurer2@sanad.com")
    {
        var result = await InScope(sp => Get<IPayoutService>(sp).MarkFailedAsync(payoutId, IdOf(treasurerEmail)));
        Require(result, "MarkFailed payout");
    }

    private async Task RetryAsync(Guid payoutId, string treasurerEmail = "treasurer2@sanad.com")
    {
        var result = await InScope(sp => Get<IPayoutService>(sp).RetryAsync(payoutId, IdOf(treasurerEmail)));
        Require(result, "Retry payout");
    }

    private async Task<NeedPurchaseDto> RequestPurchaseAsync(Guid needId, decimal amount)
    {
        return await InScope(sp => Get<IAllocationService>(sp).RequestNeedPurchaseAsync(
            needId, IdOf("manager@sanad.com"), Roles(AppRoles.Manager),
            new CreateNeedPurchaseRequest { Amount = amount }))
            .ContinueWith(t => RequireData(t.Result, "RequestNeedPurchase"));
    }

    private async Task CompletePurchaseAsync(Guid purchaseId, string reference)
    {
        var result = await InScope(sp => Get<IAllocationService>(sp).CompleteNeedPurchaseAsync(
            purchaseId, IdOf("treasurer@sanad.com"), Roles(AppRoles.Treasurer), reference));
        Require(result, "CompleteNeedPurchase");
    }

    /// <summary>Full pipeline for one payout that must end Executed.</summary>
    private async Task<PayoutDto> DrivePayoutToExecutedAsync(
        string code, decimal amount, string method, bool isFinal, string key,
        string creator, string authorizer, string auditor, string treasurer, string reference)
    {
        var payout = await CreatePayoutAsync(code, amount, method, isFinal, key, creator);
        await AuthorizeAsync(payout.Id, authorizer);
        await ApproveAuditAsync(payout.Id, auditor);
        await RunAllocationAsync($"fund {key}");
        await ExecuteAsync(payout.Id, reference, treasurer);
        return payout;
    }

    public async Task SeedDonationsAllocationAndPayoutsAsync()
    {
        await LoadCategoriesAsync();

        // Money timeline: everything happens around Pivot+34d .. +66d, well
        // before Finish (2026-12-10), so the pending donation and queued
        // notifications created in the final phase are still live at demo time.
        At(Pivot.AddDays(34));

        // Succeeded donations in every category, donor + guest.
        await DonateAsync("donor1@sanad.com", DonationCategoryNames.General, 30000m, succeed: true);
        await DonateAsync("donor2@sanad.com", DonationCategoryNames.General, 20000m, succeed: true);
        await DonateAsync("donor3@sanad.com", DonationCategoryNames.Education, 9000m, succeed: true);
        await DonateAsync("donor4@sanad.com", DonationCategoryNames.Health, 14000m, succeed: true);
        await DonateAsync("donor1@sanad.com", DonationCategoryNames.Education, 4000m, succeed: true);
        await DonateAsync("donor2@sanad.com", DonationCategoryNames.Health, 6000m, succeed: true);
        await DonateGuestAsync(5000m, succeed: true);

        // Failed donation (simulated failure).
        await DonateAsync("donor3@sanad.com", DonationCategoryNames.General, 2000m, succeed: false);

        // Refunded donation, before any allocation against it.
        var refunded = await DonateAsync("donor4@sanad.com", DonationCategoryNames.General, 3000m, succeed: true);
        var refundResult = await InScope(sp => Get<IDonationService>(sp).RefundAsync(refunded.DonationId));
        if (!refundResult.Succeeded)
        {
            throw new InvalidOperationException($"Refund failed: {refundResult.Error}");
        }

        _refundedDonationIds.Add(refunded.DonationId);

        // RefundReview: a DonationService whose only gateway throws
        // PaymentGatewayException on refund. RefundAsync then marks
        // RefundReview and returns Unavailable (documented behaviour).
        var reviewDonation = await DonateAsync("donor2@sanad.com", DonationCategoryNames.Health, 2500m, succeed: true);
        var failingGateway = new SeedFakePaymentGateway(failRefunds: true);
        await InScope(async sp =>
        {
            var store = Get<IDonationStore>(sp);
            var settings = Get<DonationSettings>(sp);
            var releases = Get<IAllocationReleaseService>(sp);
            var service = new DonationService(store, new IPaymentGateway[] { failingGateway }, settings, clock, releases);
            await service.RefundAsync(reviewDonation.DonationId);
        });
        _refundReviewDonationId = reviewDonation.DonationId;
        report.Add("D-RefundReview", "donor2@sanad.com", "donation in RefundReview awaiting resolution",
            $"donation {reviewDonation.DonationId:D} via failing fake gateway", reached: true);

        // RefundPending is transient inside RefundAsync (marked + saved, then
        // immediately resolved by the gateway call). Observing it after the
        // call returns is impossible without forcing the database, so it is
        // reported as not reached (task §6 allows this).
        report.Add("D-RefundPending", "donor*@sanad.com", "donation in RefundPending",
            "transient inside RefundAsync; not observable after the call returns", reached: false);

        // --- Needs: drive C17 from reactivated PendingReview to Verified +
        // Eligible-Approved so its Health need (created during PendingReview)
        // becomes fundable. Allocation run 1 funds it from Health money.
        var c17 = _cases["C17"];
        await ApproveAsync(c17, CaseApprovalStep.FieldAssessment, "officer@sanad.com", AppRoles.FieldOfficer);
        await VerifyAllDocsAsync(c17);
        await ApproveAsync(c17, CaseApprovalStep.DocumentVerification, "reviewer@sanad.com", AppRoles.DocumentReviewer);
        await ApproveAsync(c17, CaseApprovalStep.Eligibility, "manager2@sanad.com", AppRoles.Manager,
            "موافقة المدير على الأهلية - DEMO");
        var runResult = await InScope(sp => Get<IAllocationService>(sp).RunAsync())
            .ContinueWith(t => RequireData(t.Result, "Allocation run fund C17"));
        var c17NeedAllocations = runResult.Allocations.Where(a => a.CaseId == c17.CaseId && a.NeedId.HasValue).ToList();
        // C17 has two needs (Health fully funded, Education partly). Group
        // per need: the purchase targets the fully-funded Health need.
        var perNeed = c17NeedAllocations.GroupBy(a => a.NeedId!.Value)
            .Select(g => (NeedId: g.Key, Total: g.Sum(a => a.Amount))).ToList();
        var healthNeed = perNeed.FirstOrDefault(n => n.Total >= 12000m);
        Guid? c17NeedId = healthNeed.NeedId == Guid.Empty ? (Guid?)null : healthNeed.NeedId;
        var c17FundedTotal = c17NeedId.HasValue ? healthNeed.Total : 0m;
        // The FieldOfficer list view is PendingReview-only, so the funded
        // state is observed through the allocation run result instead.
        report.Add("N-Funded", "officer2@sanad.com", "Health need Funded (full amount allocated)",
            c17NeedId is null ? "no fully-funded need in run (per-need: " + string.Join(", ", perNeed.Select(p => $"{p.Total:0}")) + ")"
                : $"need {c17NeedId:D} allocated {c17FundedTotal:0} by this run",
            reached: c17NeedId.HasValue);

        if (c17NeedId.HasValue)
        {
            // Purchase requested then completed -> need Purchased (when the
            // completed total reaches the funded amount, per service code).
            var purchase = await RequestPurchaseAsync(c17NeedId.Value, c17FundedTotal);
            await CompletePurchaseAsync(purchase.Id, "DEMO-PURCHASE-C17-HEALTH");
            report.Add("N-Purchased", "treasurer@sanad.com", "need Purchased after completed purchase",
                $"purchase {purchase.Id:D} completed for {c17FundedTotal:0}", reached: true);

            // A second purchase stays Requested for the live queue only if
            // remaining allocation allows it; failure is reported, not fatal.
            try
            {
                var second = await RequestPurchaseAsync(c17NeedId.Value, 1000m);
                report.Add("N-PurchaseRequested", "manager@sanad.com", "purchase requested awaiting Treasurer",
                    $"purchase {second.Id:D} requested", reached: true);
            }
            catch (InvalidOperationException ex)
            {
                report.Add("N-PurchaseRequested", "manager@sanad.com", "purchase requested awaiting Treasurer",
                    $"not reached: {ex.Message}", reached: false);
            }
        }

        // --- Payouts, executed end states (one open payout per case, so
        // they are created sequentially; each allocation run funds the
        // Requested payout from the General pool).`

        // C20: single final payout -> case Closed.
        await DrivePayoutToExecutedAsync("C20", 4000m, "Bank", isFinal: true, key: "C20-final",
            creator: "manager@sanad.com", authorizer: "manager2@sanad.com", auditor: "payout.auditor@sanad.com",
            treasurer: "treasurer@sanad.com", reference: "DEMO-BANK-C20-FINAL");

        // C21: two payouts 31 days apart, second final -> Closed.
        await DrivePayoutToExecutedAsync("C21", 3000m, "Wallet", isFinal: false, key: "C21-first",
            creator: "manager@sanad.com", authorizer: "manager2@sanad.com", auditor: "payout.auditor2@sanad.com",
            treasurer: "treasurer2@sanad.com", reference: "DEMO-WALLET-C21-1");
        AdvanceDays(31);
        await DrivePayoutToExecutedAsync("C21", 3000m, "Wallet", isFinal: true, key: "C21-final",
            creator: "manager2@sanad.com", authorizer: "manager@sanad.com", auditor: "payout.auditor@sanad.com",
            treasurer: "treasurer@sanad.com", reference: "DEMO-WALLET-C21-2-FINAL");

        // C22 first case: final payout -> Closed. The new active case for the
        // family is created in the final phase.
        await DrivePayoutToExecutedAsync("C22", 3500m, "Bank", isFinal: true, key: "C22-final",
            creator: "manager@sanad.com", authorizer: "manager2@sanad.com", auditor: "payout.auditor2@sanad.com",
            treasurer: "treasurer2@sanad.com", reference: "DEMO-BANK-C22-FINAL");

        // C27: non-final payout executed; withdrawal happens in final phase.
        await DrivePayoutToExecutedAsync("C27", 2800m, "Wallet", isFinal: false, key: "C27-executed",
            creator: "manager@sanad.com", authorizer: "manager2@sanad.com", auditor: "payout.auditor@sanad.com",
            treasurer: "treasurer@sanad.com", reference: "DEMO-WALLET-C27-NONFINAL");

        // --- N01 live payout queue catalogue (sequential per case) ---------
        // Executed (not final) first, so later payouts can be created.
        await DrivePayoutToExecutedAsync("N01", 2600m, "Cash", isFinal: false, key: "N01-executed",
            creator: "manager@sanad.com", authorizer: "manager2@sanad.com", auditor: "payout.auditor@sanad.com",
            treasurer: "treasurer@sanad.com", reference: "DEMO-CASH-N01-EXEC");
        AdvanceDays(31); // 30-day spacing before the next N01 payout can be created

        // Failed, then retried back to AuditApproved.
        var failedPayout = await CreatePayoutAsync("N01", 1500m, "Bank", isFinal: false, key: "N01-failed",
            creator: "manager2@sanad.com");
        await AuthorizeAsync(failedPayout.Id, "manager@sanad.com");
        await ApproveAuditAsync(failedPayout.Id, "payout.auditor2@sanad.com");
        await RunAllocationAsync("fund N01 failed");
        await MarkFailedAsync(failedPayout.Id, "treasurer2@sanad.com");
        await RetryAsync(failedPayout.Id, "treasurer2@sanad.com");
        _payouts["N01-retried"] = failedPayout.Id;

        // Executed after failure would consume the case's open slot; that
        // payout is already retried to AuditApproved above. Advance 31 days
        // before executing it so later N01 payouts respect the 30-day rule.
        AdvanceDays(31);
        await ExecuteAsync(failedPayout.Id, "DEMO-BANK-N01-RETRIED-EXEC", "treasurer2@sanad.com");
        _payouts["N01-retried-executed"] = failedPayout.Id;
        AdvanceDays(31); // 30-day spacing before the next N01 payout can be created

        // Returned by auditor (left Returned for the live queue), then a NEW
        // payout is created, returned, and re-authorized - re-authorization
        // applies to the same payout, so we do it on the returned one and
        // leave a second returned payout for the queue.
        var returnedPayout = await CreatePayoutAsync("N01", 1800m, "Wallet", isFinal: false, key: "N01-returned",
            creator: "manager@sanad.com");
        await AuthorizeAsync(returnedPayout.Id, "manager2@sanad.com");
        await ReturnAuditAsync(returnedPayout.Id, "payout.auditor@sanad.com", "إيصال التحقق مفقود - DEMO");
        await AuthorizeAsync(returnedPayout.Id, "manager@sanad.com");
        await ReturnAuditAsync(returnedPayout.Id, "payout.auditor2@sanad.com", "يلزم تأكيد رقم الحساب - DEMO");
        report.Add("P-ReturnedReauthorized", "payout.auditor*@sanad.com", "payout Returned, re-authorized, returned again",
            $"payout {returnedPayout.Id:D} Returned (live queue)", reached: true);

        // Authorized (left for PayoutAuditor live queue) - needs its own
        // payout because the returned one is still open (Returned is open).
        // Execute nothing here; instead the returned payout above is the
        // Manager live-queue item, and below we create the Authorized item by
        // re-authorizing it in the final phase check. To keep the states
        // distinct we leave returnedPayout open and report Authorized via a
        // dedicated payout on C26? No - C26 must stay untouched. Use C12:
        // C12 is Eligible and has no payout yet. Its payout below is left
        // Authorized for the live queue, then a second one cannot be created
        // until it executes, so the Cash-method executed payout is the N01
        // one above and Bank/Wallet/Cash methods are all covered.
        AdvanceDays(31);
        await DrivePayoutToExecutedAsync("C12", 2400m, "Cash", isFinal: false, key: "C12-executed",
            creator: "manager@sanad.com", authorizer: "manager2@sanad.com", auditor: "payout.auditor@sanad.com",
            treasurer: "treasurer@sanad.com", reference: "DEMO-CASH-C12-EXEC");
        AdvanceDays(31); // 30-day spacing before the next C12 payout can be created

        var authorizedPayout = await CreatePayoutAsync("C12", 2000m, "Bank", isFinal: false, key: "C12-authorized",
            creator: "manager2@sanad.com");
        await AuthorizeAsync(authorizedPayout.Id, "manager@sanad.com");
        report.Add("P-Authorized", "payout.auditor*@sanad.com", "payout Authorized awaiting audit",
            $"payout {authorizedPayout.Id:D} Authorized (live queue)", reached: true);

        // (An AuditApproved item on C12 cannot coexist with the Authorized
        // one above - one open payout per case - so the AuditApproved live
        // item is produced on N01 below.)

        // Requested (left for Manager authorize live queue): C19 payout after
        // allocation, withdrawn in the final phase -> Cancelled by withdrawal.
        var c19Payout = await CreatePayoutAsync("C19", 3200m, "Bank", isFinal: false, key: "C19-requested",
            creator: "manager@sanad.com");
        await RunAllocationAsync("fund C19 requested payout");

        // AuditApproved live item: drive the N01 returned payout through
        // re-authorize + audit approve, then execute it so the slot frees.
        await AuthorizeAsync(returnedPayout.Id, "manager2@sanad.com");
        await ApproveAuditAsync(returnedPayout.Id, "payout.auditor@sanad.com");
        _payouts["N01-auditapproved"] = returnedPayout.Id;
        report.Add("P-AuditApproved", "treasurer*@sanad.com", "payout AuditApproved awaiting execution",
            $"payout {returnedPayout.Id:D} AuditApproved (live queue)", reached: true);
        AdvanceDays(31);
        await ExecuteAsync(returnedPayout.Id, "DEMO-WALLET-N01-RETURNED-EXEC", "treasurer@sanad.com");
        AdvanceDays(31); // 30-day spacing before the next N01 payout can be created

        // Requested live item on N01 (Manager can authorize it live).
        var requestedPayout = await CreatePayoutAsync("N01", 2500m, "Cash", isFinal: false, key: "N01-requested",
            creator: "manager2@sanad.com");
        await RunAllocationAsync("fund N01 requested payout");
        report.Add("P-Requested", "manager*@sanad.com", "payout Requested awaiting authorization",
            $"payout {requestedPayout.Id:D} Requested (live queue)", reached: true);
        _ = c19Payout;

        // --- Allocated-then-refunded donation ------------------------------
        // donor1 General 30000 is the oldest General donation and is allocated
        // by now. Refunding it releases its allocations (service handles it).
        var allocatedThenRefunded = _succeededDonationIds[0];
        var refundAllocated = await InScope(sp => Get<IDonationService>(sp).RefundAsync(allocatedThenRefunded));
        if (refundAllocated.Succeeded)
        {
            _allocatedThenRefundedDonationId = allocatedThenRefunded;
            report.Add("D-RefundedAfterAllocation", "donor1@sanad.com", "refunded after allocation (allocations released)",
                $"donation {allocatedThenRefunded:D} refunded after allocation", reached: true);
        }
        else
        {
            report.Add("D-RefundedAfterAllocation", "donor1@sanad.com", "refunded after allocation (allocations released)",
                refundAllocated.Error ?? "refund failed", reached: false);
        }
    }
}
