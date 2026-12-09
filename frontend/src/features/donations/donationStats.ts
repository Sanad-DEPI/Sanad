import type { Donation } from '../../types/donations'

export const isSucceeded = (donation: Donation) => donation.status?.toLowerCase() === 'succeeded'

/** Summaries derived only from the donor's own returned donations. */
export function summarize(donations: Donation[]) {
  const done = donations.filter(isSucceeded)
  const total = done.reduce((sum, donation) => sum + (donation.amount ?? 0), 0)
  const latest = [...done].sort((a, b) => Date.parse(b.createdAtUtc ?? '') - Date.parse(a.createdAtUtc ?? ''))[0] ?? null
  return { total, count: done.length, latest, currency: done[0]?.currency ?? null }
}
