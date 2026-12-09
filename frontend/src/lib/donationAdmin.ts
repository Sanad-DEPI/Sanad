import type { Donation } from '../types/donations'

const norm = (value: string | null) => (value ?? '').replace(/[\s_-]/g, '').toLowerCase()

/**
 * UNVERIFIED: donation statuses are not in the upload. "Succeeded" and "Refunded" are the Part 3
 * assumptions; a pending refund is any status that mentions a refund but is not "Refunded"
 * ("RefundRequested" is what the controller writes to the audit trail).
 */
export const canStartRefund = (donation: Donation) => norm(donation.status) === 'succeeded'

export function hasPendingRefund(donation: Donation): boolean {
  const s = norm(donation.status)
  return s.includes('refund') && s !== 'refunded'
}

export interface DonationFilters {
  status: string
  category: string
  /** yyyy-mm-dd from a date input; compared against the donation's UTC date. */
  from: string
  to: string
}

export const noDonationFilters: DonationFilters = { status: '', category: '', from: '', to: '' }

/** GET /donations has no filter parameters, so filters apply to the rows already loaded (one page). */
export function filterDonations(rows: Donation[], filters: DonationFilters): Donation[] {
  return rows.filter((row) => {
    if (filters.status && norm(row.status) !== norm(filters.status)) return false
    if (filters.category && row.categoryName !== filters.category) return false
    const day = row.createdAtUtc ? row.createdAtUtc.slice(0, 10) : null
    if (filters.from && (!day || day < filters.from)) return false
    if (filters.to && (!day || day > filters.to)) return false
    return true
  })
}

/** Distinct values for a filter select, in first-seen order. */
export function distinct(values: (string | null)[]): string[] {
  return Array.from(new Set(values.filter((value): value is string => Boolean(value))))
}
