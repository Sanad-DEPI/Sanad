import { describe, expect, it } from 'vitest'
import { attentionItems, attentionRoute, chartBars, dashboardSections, isMoneyKey, toRange } from './dashboard'

describe('toRange', () => {
  it('sends nothing when no dates are chosen', () => {
    expect(toRange('', '')).toEqual({ ok: true, from: undefined, to: undefined })
  })

  it('includes the chosen end day by sending the next day as the exclusive end', () => {
    expect(toRange('2026-12-01', '2026-12-09')).toEqual({ ok: true, from: '2026-12-01T00:00:00.000Z', to: '2026-12-10T00:00:00.000Z' })
  })

  it('allows a single day', () => {
    expect(toRange('2026-12-09', '2026-12-09')).toEqual({ ok: true, from: '2026-12-09T00:00:00.000Z', to: '2026-12-10T00:00:00.000Z' })
  })

  it('rejects a start after the end', () => {
    expect(toRange('2026-12-10', '2026-12-09')).toEqual({ ok: false, error: 'rangeInvalid' })
  })
})

describe('dashboardSections', () => {
  const raw = {
    generatedAtUtc: '2026-12-09T10:00:00Z',
    cases: { total: 10, byStatus: { Draft: 2, PendingReview: 5, Approved: 3 }, nested: [{ status: 'Draft', count: 2 }] },
    donations: { totalAmount: 1500.5, count: 4 },
    empty: {},
    note: null,
  }

  it('builds a summary, one section per object, groups and lists, and skips empty ones', () => {
    const sections = dashboardSections(raw)
    expect(sections.map((section) => section.key)).toEqual(['summary', 'cases', 'donations'])
    const cases = sections[1]
    expect(cases.fields).toEqual([{ key: 'total', value: 10 }])
    expect(cases.groups[0].key).toBe('byStatus')
    expect(cases.lists[0].rows).toHaveLength(1)
  })

  it('returns nothing for a response without data', () => {
    expect(dashboardSections(null)).toEqual([])
    expect(dashboardSections({})).toEqual([])
  })
})

describe('chartBars', () => {
  it('charts a group of plain counts', () => {
    expect(chartBars([{ key: 'a', value: 2 }, { key: 'b', value: 5 }])).toEqual([{ key: 'a', value: 2 }, { key: 'b', value: 5 }])
  })

  it('does not chart a single value, mixed values, money or percentages', () => {
    expect(chartBars([{ key: 'a', value: 2 }])).toEqual([])
    expect(chartBars([{ key: 'a', value: 2 }, { key: 'b', value: 'x' }])).toEqual([])
    expect(chartBars([{ key: 'totalAmount', value: 2 }, { key: 'b', value: 5 }])).toEqual([])
    expect(chartBars([{ key: 'approvalRate', value: 2 }, { key: 'b', value: 5 }])).toEqual([])
  })
})

describe('isMoneyKey', () => {
  it('treats amounts as money and counts as numbers', () => {
    expect(isMoneyKey('totalAmount')).toBe(true)
    expect(isMoneyKey('fundedAmount')).toBe(true)
    expect(isMoneyKey('amountCount')).toBe(false)
    expect(isMoneyKey('familyCount')).toBe(false)
  })
})

describe('attention', () => {
  it('maps each counted item to its operational page', () => {
    expect(attentionRoute('pendingPayouts')).toBe('/payouts')
    expect(attentionRoute('casesAwaitingDecision')).toBe('/manager/cases')
    expect(attentionRoute('refundRequests')).toBe('/donations')
    expect(attentionRoute('unfundedNeeds')).toBe('/manager/needs')
    expect(attentionRoute('somethingElse')).toBeNull()
  })

  it('reads an object or a list, and drops zero counts', () => {
    expect(attentionItems({ needsAttention: { pendingPayouts: 2, casesAwaitingDecision: 0 } })).toEqual([{ key: 'pendingPayouts', count: 2, to: '/payouts' }])
    expect(attentionItems({ attention: [{ type: 'refundRequests', count: 3 }] })).toEqual([{ key: 'refundRequests', count: 3, to: '/donations' }])
    expect(attentionItems({ cases: { total: 1 } })).toEqual([])
  })
})
