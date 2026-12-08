using SANAD.Domain.Constants;

namespace SANAD.Application.Features.Allocations;

/// <summary>
/// Pure allocation algorithm. Needs are served in descending PriorityScore (older needs first on
/// ties). Donations are used oldest first. It never allocates more than a donation still has or
/// than a need still lacks, and a need that does not allow partial assistance is only funded when
/// the whole remaining amount can be covered (FR-ALL-4 and FR-ALL-8).
///
/// Category-specific donations fund only a matching specific need. General donations are
/// reserved for eligible cases and never fund a category-specific need.
/// </summary>
public static class AllocationPlanner
{
    public static IReadOnlyList<PlannedAllocation> Plan(
        IReadOnlyList<UnallocatedDonation> donations,
        IReadOnlyList<PrioritizedNeed> needs)
    {
        var pools = donations
            .Where(donation => donation.Remaining > 0)
            .OrderBy(donation => donation.ConfirmedAt)
            .ThenBy(donation => donation.DonationId)
            .Select(donation => new Pool(donation))
            .ToList();

        var plan = new List<PlannedAllocation>();

        var ordered = needs
            .Where(item => item.Need.Remaining > 0)
            .OrderByDescending(item => item.PriorityScore)
            .ThenBy(item => item.Need.CreatedAt)
            .ThenBy(item => item.Need.NeedId);

        foreach (var item in ordered)
        {
            var need = item.Need;
            var usable = pools.Where(pool => pool.Remaining > 0 && Matches(pool.Donation.CategoryName, need.Category)).ToList();
            var available = usable.Sum(pool => pool.Remaining);

            if (available <= 0 || (!need.PartialAllowed && available < need.Remaining))
            {
                continue;
            }

            var stillNeeded = need.Remaining;
            foreach (var pool in usable)
            {
                if (stillNeeded <= 0)
                {
                    break;
                }

                var amount = Math.Min(stillNeeded, pool.Remaining);
                plan.Add(new PlannedAllocation(pool.Donation.DonationId, need.NeedId, need.CaseId, amount));
                pool.Remaining -= amount;
                stillNeeded -= amount;
            }
        }

        return plan;
    }

    public static IReadOnlyList<PlannedAllocation> PlanGeneralPayouts(
        IReadOnlyList<UnallocatedDonation> donations,
        IReadOnlyList<PrioritizedPayoutFunding> payouts)
    {
        var pools = donations
            .Where(donation =>
                donation.Remaining > 0 &&
                string.Equals(donation.CategoryName, DonationCategoryNames.General, StringComparison.OrdinalIgnoreCase))
            .OrderBy(donation => donation.ConfirmedAt)
            .ThenBy(donation => donation.DonationId)
            .Select(donation => new Pool(donation))
            .ToList();

        var plan = new List<PlannedAllocation>();
        var ordered = payouts
            .Where(item => item.Payout.Amount > 0)
            .OrderByDescending(item => item.PriorityScore)
            .ThenBy(item => item.Payout.CreatedAt)
            .ThenBy(item => item.Payout.PayoutId);

        foreach (var item in ordered)
        {
            var available = pools.Sum(pool => pool.Remaining);
            if (available < item.Payout.Amount)
            {
                continue;
            }

            var remaining = item.Payout.Amount;
            foreach (var pool in pools)
            {
                if (remaining <= 0)
                {
                    break;
                }

                var amount = Math.Min(remaining, pool.Remaining);
                if (amount <= 0)
                {
                    continue;
                }

                plan.Add(new PlannedAllocation(
                    pool.Donation.DonationId,
                    null,
                    item.Payout.CaseId,
                    amount,
                    item.Payout.PayoutId));
                pool.Remaining -= amount;
                remaining -= amount;
            }
        }

        return plan;
    }

    private static bool Matches(string donationCategory, string needCategory) =>
        string.Equals(donationCategory, needCategory, StringComparison.OrdinalIgnoreCase);

    private sealed class Pool(UnallocatedDonation donation)
    {
        public UnallocatedDonation Donation { get; } = donation;

        public decimal Remaining { get; set; } = donation.Remaining;
    }
}
