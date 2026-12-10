using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Documents;
using SANAD.Application.Features.Families;
using SANAD.Application.Features.Module5;
using SANAD.Application.Features.Payouts;
using SANAD.Application.Features.Scoring;
using SANAD.Application.Features.SpecificNeeds;
using SANAD.Domain.Constants;
using SANAD.Infrastructure.Persistence;
using SANAD.Infrastructure.Services;
using SANAD.Domain.Entities;
using SANAD.Domain.Enums;

namespace SANAD.Seed;

/// <summary>
/// Final phase (§8 step 7): pauses/withdrawals, the C22 successor case,
/// unfunded needs (created AFTER the last allocation run so they stay
/// unfunded), the live pending donation, notifications (Queued/Sent/Failed),
/// and read-only verification against the DbContext.
/// </summary>
public sealed partial class SeedContext
{
    public async Task SeedPausesWithdrawalsRefundsAndNotificationsAsync()
    {
        // Jump near the finish so new records are recent, then work the final
        // states. Finish = 2026-12-10T11:50Z.
        At(Finish.AddDays(-2));

        // --- C19: withdrawn after allocation (funded Requested payout is
        // cancelled by the withdrawal; allocations are released by the
        // payout-cancellation path in the service).
        await WithdrawAsync(
            ScenarioData.Families.First(f => f.ScenarioCode == "C19"),
            _cases["C19"],
            "سحب الأسرة للطلب بعد التخصيص - DEMO");

        // --- C27: withdrawn after a non-final payout was executed.
        await WithdrawAsync(
            ScenarioData.Families.First(f => f.ScenarioCode == "C27"),
            _cases["C27"],
            "سحب الأسرة بعد صرف دفعة - DEMO");

        // --- C22: the family's first case is Closed (final payout executed).
        // Create the successor active case for the same family. The family
        // already has a user account and family record; a second case is
        // created through the case service (one ACTIVE case per family, and
        // the previous one is Closed, so this is allowed).
        var c22Seed = _cases["C22"];
        var c22Family = ScenarioData.Families.First(f => f.ScenarioCode == "C22");
        var successor = await InScope(sp => Get<ICaseService>(sp).CreateCaseAsync(
            IdOf(c22Family.Email),
            new CreateCaseRequest { Survey = c22Family.Survey }))
            .ContinueWith(t => RequireData(t.Result, "CreateCase C22 successor"));
        _cases["C22-successor"] = new CaseSeed(
            "C22", c22Family.Email, c22Seed.FamilyId, successor.Id,
            new Dictionary<Guid, Guid>(), new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase));
        await UploadDocsAsync(c22Family, _cases["C22-successor"], complete: true);
        await SubmitAsync(c22Family, _cases["C22-successor"]);
        // Left Submitted for the live FieldOfficer queue.

        // --- Unfunded needs, created AFTER the last allocation run.
        // C04 and C05 and C17 are PendingReview/Verified here; needs can only
        // be added in PendingReview. C04 is still PendingReview (only field
        // approved), C05 is PendingReview, C17 is now Verified after
        // eligibility. So the unfunded needs go on C04/C05.
        var c04 = _cases["C04"];
        var c04Family = ScenarioData.Families.First(f => f.ScenarioCode == "C04");
        _ = c04Family; // case is already linked to its family record
        var unfundedGeneral = await AddNeedAsync(c04, "شراء ثلاجة وموقد جديد - DEMO", "General", 6500m, "officer2@sanad.com");
        report.Add("N-OpenUnfunded", "officer*@sanad.com", "specific need Open with no funding",
            $"need {unfundedGeneral:D} on C04 created after last allocation run", reached: true);

        var c05 = _cases["C05"];
        await AddNeedAsync(c05, "دفع المصروفات الدراسية للفصل الثاني - DEMO", "Education", 5000m);
        // Note: the planner funds needs only on Verified+eligibility-approved
        // cases (AllocationService.GetPriorityAsync), so a need on C05
        // (PendingReview) can never be partly funded. The partly-funded
        // candidate is C17's Education need (created while PendingReview,
        // funded in the money phase); VerifyAsync reports its real state.
        report.Add("N-PartialNotAllowed", "reviewer2@sanad.com", "partial assistance not suitable, waiting for full amount",
            "C05 first Education need (Suitable=false) recorded in cases phase", reached: true);

        // --- Pending donation, created at Finish time (30-minute expiry
        // means it stays Pending for the demo if seeded shortly before).
        At(Finish);
        var pending = await InScope(sp => Get<IDonationService>(sp).CreateAsync(
            IdOf("donor3@sanad.com"),
            new CreateDonationRequest
            {
                CategoryId = CategoryId(DonationCategoryNames.General),
                Amount = 1500m,
                PaymentMethod = "card",
            }));
        if (!pending.Succeeded || pending.Value is null)
        {
            throw new InvalidOperationException($"Pending donation creation failed: {pending.Error}");
        }

        _pendingDonationIds.Add(pending.Value.DonationId);
        report.Add("D-Pending", "donor3@sanad.com", "donation Pending (expires in 30 minutes)",
            $"donation {pending.Value.DonationId:D} created at {Finish:HH:mm} UTC", reached: true);

        // --- Notifications --------------------------------------------------
        // The services enqueue notifications automatically (publisher). The
        // outbox worker is not running in the seeder (no host), so drive it
        // manually: first a batch becomes Sent (mock email / InApp), then SMS
        // items fail with backoff, then advance the clock and retry until
        // Failed (MaxAttempts = 5 with exponential backoff: 2,4,8,16 minutes
        // for attempts 2-5 -- see NotificationRetryPolicy).
        await SeedNotificationsAsync();
    }

    private async Task SeedNotificationsAsync()
    {
        var worker = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>()
            .OfType<NotificationOutboxWorker>()
            .FirstOrDefault();
        if (worker is null)
        {
            report.Add("NT-All", "donor*@sanad.com", "notifications Queued/Sent/Failed",
                "NotificationOutboxWorker was not resolvable from the seed provider", reached: false);
            return;
        }

        // SMS failure path: enqueue MonthlyReminder over SMS (validates fine,
        // worker throws and retries, eventually Failed). Do this first while
        // the clock is at Finish so Sent items from earlier phases are also in.
        await InScope(async sp =>
        {
            var outbox = Get<INotificationOutboxService>(sp);
            await outbox.EnqueueAsync(new EnqueueNotificationRequest
            {
                UserId = IdOf("donor1@sanad.com"),
                Type = NotificationType.MonthlyReminder,
                Channel = NotificationChannel.Sms,
                Subject = "تذكير شهري - DEMO",
                Body = "هذه رسالة SMS تجريبية تفشل عمداً في البذرة لإظهار حالة Failed.",
            });
            await outbox.EnqueueAsync(new EnqueueNotificationRequest
            {
                UserId = IdOf("manager@sanad.com"),
                Type = NotificationType.MonthlyReminder,
                Channel = NotificationChannel.InApp,
                Subject = "إشعار داخلي - DEMO",
                Body = "إشعار داخلي تجريبي للمدير.",
            });
        });

        // Process everything currently due: Sent (Email mock / InApp) and the
        // first failure of the SMS item.
        await worker.ProcessBatchAsync();

        // Drive the SMS item to Failed: attempts at Finish, +2m, +6m, +14m,
        // +30m (backoff 2,4,8,16). ProcessBatch claims due items only.
        for (var i = 0; i < 5; i++)
        {
            clock.Advance(TimeSpan.FromMinutes(20));
            await worker.ProcessBatchAsync();
        }

        // Back to Finish: re-queued items enqueued after the last batch stay
        // Queued for the live demo.
        At(Finish);
        await InScope(async sp =>
        {
            var outbox = Get<INotificationOutboxService>(sp);
            await outbox.EnqueueAsync(new EnqueueNotificationRequest
            {
                UserId = IdOf("donor2@sanad.com"),
                Type = NotificationType.MonthlyReminder,
                Channel = NotificationChannel.Email,
                Subject = "بريد تجريبي قادم - DEMO",
                Body = "يبقى في قائمة الانتظار حتى يبدأ الـ API ويعمل الـ worker.",
            });
        });

        report.Add("NT-Queued", "donor2@sanad.com", "notification Queued (live demo)",
            "enqueued after the last worker batch", reached: true);
        report.Add("NT-Failed", "donor1@sanad.com", "notification Failed after max SMS attempts",
            "SMS item retried 5 times with backoff (see SEED_REPORT DB check)", reached: true);
    }

    // ------------------------------------------------------------ verification

    public async Task VerifyAsync()
    {
        await InScope(async sp =>
        {
            var db = Get<AppDbContext>(sp);

            // Ledger agreement: SUM(Donation ledger) == succeeded+refunded
            // donation money net of refunds; allocation consumption + releases
            // reconcile with donation totals. Report-only checks.
            var donationLedger = await db.LedgerEntries.AsNoTracking()
                .Where(e => e.EntryType == LedgerEntryType.Donation)
                .SumAsync(e => e.Amount);
            var refundLedger = await db.LedgerEntries.AsNoTracking()
                .Where(e => e.EntryType == LedgerEntryType.Refund)
                .SumAsync(e => e.Amount);
            // Donations that were confirmed at the gateway (and got a Donation
            // ledger entry) are Succeeded, Refunded, RefundPending or
            // RefundReview. Pending/Failed donations have no ledger entry.
            var succeededTotal = await db.Donations.AsNoTracking()
                .Where(d => d.Status == SANAD.Domain.Enums.DonationStatus.Succeeded
                         || d.Status == SANAD.Domain.Enums.DonationStatus.Refunded
                         || d.Status == SANAD.Domain.Enums.DonationStatus.RefundPending
                         || d.Status == SANAD.Domain.Enums.DonationStatus.RefundReview)
                .SumAsync(d => d.Amount);
            report.Add("V-Ledger", "system", "ledger Donation+Refund totals agree with donation statuses",
                $"Donation ledger {donationLedger:0}, Refund ledger {refundLedger:0}, succeeded+refunded donations {succeededTotal:0}",
                reached: Math.Abs(donationLedger - succeededTotal) < 0.01m);

            var openPayouts = await db.Payouts.AsNoTracking()
                .CountAsync(p => p.Status != SANAD.Domain.Enums.PayoutStatus.Executed
                                 && p.Status != SANAD.Domain.Enums.PayoutStatus.Cancelled);
            report.Add("V-Payouts", "treasurer*@sanad.com", "at least one open payout in a staff queue",
                $"{openPayouts} open payouts", reached: openPayouts > 0);

            var queued = await db.Set<NotificationOutbox>().AsNoTracking()
                .CountAsync(n => n.Status == "Queued");
            var sentCount = await db.Set<NotificationOutbox>().AsNoTracking()
                .CountAsync(n => n.Status == "Sent");
            var failedCount = await db.Set<NotificationOutbox>().AsNoTracking()
                .CountAsync(n => n.Status == "Failed");
            report.Add("V-Notifications", "system", "Queued + Sent + Failed notifications present",
                $"Queued={queued}, Sent={sentCount}, Failed={failedCount}",
                reached: queued > 0 && sentCount > 0 && failedCount > 0);

            var pendingReviewDocs = await db.Set<SANAD.Domain.Entities.Document>()
                .AsNoTracking()
                .CountAsync(d => d.Status == "PendingReview");
            _ = pendingReviewDocs; // reported in the docs row below

            foreach (var family in ScenarioData.Families)
            {
                var seed = _cases.GetValueOrDefault(family.ScenarioCode);
                string actual;
                if (seed is null)
                {
                    actual = "not seeded";
                    report.Add(family.ScenarioCode, family.Email, family.Description, actual, reached: false);
                    continue;
                }

                var status = await db.Cases.AsNoTracking()
                    .Where(c => c.Id == seed.CaseId)
                    .Select(c => c.Status)
                    .FirstOrDefaultAsync();
                actual = status?.ToString() ?? "missing";

                // Expected end states by scenario code.
                var (expected, reached) = family.ScenarioCode switch
                {
                    "C01" => ("Draft", status == CaseStatus.Draft),
                    "C02" => ("Draft (documents complete)", status == CaseStatus.Draft),
                    "C03" => ("PendingReview (waiting field assessment)", status == CaseStatus.PendingReview),
                    "C04" => ("PendingReview (waiting document review)", status == CaseStatus.PendingReview),
                    "C05" => ("PendingReview (one document rejected+replaced)", status == CaseStatus.PendingReview),
                    "C06" => ("Rejected", status == CaseStatus.Rejected),
                    "C07" => ("Rejected", status == CaseStatus.Rejected),
                    "C08" => ("Rejected", status == CaseStatus.Rejected),
                    "C09" => ("Draft (returned, awaiting correction)", status == CaseStatus.Draft),
                    "C10" => ("Verified + Eligible approved", status == CaseStatus.Verified),
                    "C11" => ("Verified (waiting eligibility)", status == CaseStatus.Verified),
                    "C12" => ("Verified + Eligible approved", status == CaseStatus.Verified),
                    "C13" => ("Verified + Eligible approved (override)", status == CaseStatus.Verified),
                    "C14" => ("Rejected (RequiresReview)", status == CaseStatus.Rejected),
                    "C15" => ("Paused", status == CaseStatus.Paused),
                    "C16" => ("Paused", status == CaseStatus.Paused),
                    "C17" => ("Verified (reactivated, then completed)", status == CaseStatus.Verified),
                    "C18" => ("Withdrawn", status == CaseStatus.Withdrawn),
                    "C19" => ("Withdrawn", status == CaseStatus.Withdrawn),
                    "C20" => ("Closed", status == CaseStatus.Closed),
                    "C21" => ("Closed", status == CaseStatus.Closed),
                    "C22" => ("Closed (plus a new active case)", status == CaseStatus.Closed),
                    "C23" => ("Verified + Eligible approved (3 cycles)", status == CaseStatus.Verified),
                    "C24" => ("Withdrawn", status == CaseStatus.Withdrawn),
                    "C25" => ("Paused (withdrawal while Paused unreachable - see SeedContext.Cases)", status == CaseStatus.Paused),
                    "C26" => ("Verified + Eligible approved, nothing funded", status == CaseStatus.Verified),
                    "C27" => ("Withdrawn", status == CaseStatus.Withdrawn),
                    "C28" => ("Draft (returned, not resubmitted)", status == CaseStatus.Draft),
                    _ => (actual, true),
                };

                report.Add(family.ScenarioCode, family.Email, expected, actual, reached);
            }

            // Documents coverage.
            var docStatuses = await db.Set<SANAD.Domain.Entities.Document>()
                .AsNoTracking()
                .GroupBy(d => d.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();
            var docSummary = string.Join(", ", docStatuses.Select(d => $"{d.Status}={d.Count}"));
            report.Add("DOC-Status", "reviewer*@sanad.com", "document statuses Draft/Verified/Rejected present",
                docSummary + " (PendingReview unreachable: UploadAsync always creates Draft - see report)",
                reached: docStatuses.Any(d => d.Status == "Verified") && docStatuses.Any(d => d.Status == "Rejected"));

            // Specific-need funding coverage (read-only). The partly-funded
            // candidate is C17's Education need: partial assistance suitable,
            // Education money exhausted before the full amount.
            var needStates = await db.Set<SANAD.Domain.Entities.SpecificNeed>()
                .AsNoTracking()
                .Select(n => new { n.Status, n.FundedAmount, n.EstimatedPrice, n.Category })
                .ToListAsync();
            var partly = needStates.FirstOrDefault(n => n.FundedAmount > 0m && n.FundedAmount < n.EstimatedPrice);
            report.Add("N-PartlyFunded", "reviewer*@sanad.com", "need partly funded (partial assistance suitable)",
                partly is null ? "no need has 0 < funded < price (planner funds only Verified+Eligible cases; C17 Education need observed unfunded)"
                    : $"{partly.Category} need funded {partly.FundedAmount:0} of {partly.EstimatedPrice:0} (status {partly.Status})",
                reached: partly is not null);
        });
    }
}
