import { describe, expect, it } from 'vitest'
import type { Donation } from '../types/donations'
import { canStartRefund, distinct, filterDonations, hasPendingRefund, noDonationFilters } from './donationAdmin'

const d = (over: Partial<Donation>): Donation => ({
  id: 'x', amount: 100, fee: null, currency: null, status: 'Succeeded', categoryName: 'Food',
  createdAtUtc: '2026-03-10T08:00:00Z', expiresAtUtc: null, receiptNumber: null, ...over,
})

describe('refund state', () => {
  it('lets a refund start only on a succeeded donation', () => {
    expect(canStartRefund(d({ status: 'Succeeded' }))).toBe(true)
    for (const status of ['Pending', 'Failed', 'Refunded', 'RefundRequested', null]) expect(canStartRefund(d({ status }))).toBe(false)
  })
  it('treats a refund status other than Refunded as awaiting resolution', () => {
    expect(hasPendingRefund(d({ status: 'RefundRequested' }))).toBe(true)
    expect(hasPendingRefund(d({ status: 'refund_pending' }))).toBe(true)
    expect(hasPendingRefund(d({ status: 'Refunded' }))).toBe(false)
    expect(hasPendingRefund(d({ status: 'Succeeded' }))).toBe(false)
  })
})

describe('filterDonations', () => {
  const rows = [
    d({ id: 'a', status: 'Succeeded', categoryName: 'Food', createdAtUtc: '2026-03-10T08:00:00Z' }),
    d({ id: 'b', status: 'Pending', categoryName: 'Health', createdAtUtc: '2026-03-12T08:00:00Z' }),
    d({ id: 'c', status: 'Succeeded', categoryName: 'Health', createdAtUtc: null }),
  ]
  const ids = (list: Donation[]) => list.map((row) => row.id)
  it('returns everything without filters', () => expect(ids(filterDonations(rows, noDonationFilters))).toEqual(['a', 'b', 'c']))
  it('filters by status ignoring case and separators', () => {
    expect(ids(filterDonations(rows, { ...noDonationFilters, status: 'succeeded' }))).toEqual(['a', 'c'])
  })
  it('filters by category', () => expect(ids(filterDonations(rows, { ...noDonationFilters, category: 'Health' }))).toEqual(['b', 'c']))
  it('filters by an inclusive date range and drops undated rows when a range is set', () => {
    expect(ids(filterDonations(rows, { ...noDonationFilters, from: '2026-03-11' }))).toEqual(['b'])
    expect(ids(filterDonations(rows, { ...noDonationFilters, to: '2026-03-10' }))).toEqual(['a'])
    expect(ids(filterDonations(rows, { ...noDonationFilters, from: '2026-03-10', to: '2026-03-12' }))).toEqual(['a', 'b'])
  })
  it('lists distinct non-empty values', () => expect(distinct(['A', null, 'B', 'A'])).toEqual(['A', 'B']))
})
