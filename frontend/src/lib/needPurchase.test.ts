import { describe, expect, it } from 'vitest'
import type { OfficerNeed } from '../types/staff'
import { canRequestPurchase, isFundedNeed } from './needPurchase'
import { isGuid } from './guid'
import { resultShape } from './resultShape'

const need = (patch: Partial<OfficerNeed>): OfficerNeed => ({ id: 'n1', description: 'Fridge', category: 'Home', estimatedPrice: 5000, fundedAmount: 0, status: 'Open', ...patch })

describe('purchase eligibility', () => {
  it('treats a need as funded by its status or by its funded amount', () => {
    expect(isFundedNeed(need({ status: 'Funded' }))).toBe(true)
    expect(isFundedNeed(need({ fundedAmount: 5000 }))).toBe(true)
    expect(isFundedNeed(need({ fundedAmount: 2500 }))).toBe(false)
    expect(isFundedNeed(need({ fundedAmount: null, estimatedPrice: null }))).toBe(false)
  })

  it('offers a purchase for a funded need only once', () => {
    expect(canRequestPurchase(need({ fundedAmount: 5000 }))).toBe(true)
    expect(canRequestPurchase(need({ fundedAmount: 5000, status: 'PurchaseRequested' }))).toBe(false)
    expect(canRequestPurchase(need({ status: 'Open' }))).toBe(false)
  })
})

describe('guid and result shape', () => {
  it('recognizes canonical ids only', () => {
    expect(isGuid('3fa85f64-5717-4562-b3fc-2c963f66afa6')).toBe(true)
    expect(isGuid(' 3FA85F64-5717-4562-B3FC-2C963F66AFA6 ')).toBe(true)
    expect(isGuid('12345')).toBe(false)
  })

  it('splits a result into fields, tables and nested objects without dropping anything', () => {
    const shape = resultShape({ allocatedCount: 3, totalAllocated: 900, items: [{ caseId: 'a', amount: 300 }], summary: { skipped: 1 }, empty: [] })
    expect(shape.fields.map((f) => f.key)).toEqual(['allocatedCount', 'totalAllocated'])
    expect(shape.tables).toEqual([{ key: 'items', rows: [[{ key: 'caseId', value: 'a' }, { key: 'amount', value: 300 }]] }])
    expect(shape.objects).toEqual([{ key: 'summary', fields: [{ key: 'skipped', value: 1 }] }])
  })

  it('handles a bare array and a bare scalar', () => {
    expect(resultShape([{ a: 1 }]).tables).toHaveLength(1)
    expect(resultShape(5).fields).toEqual([{ key: 'value', value: 5 }])
    expect(resultShape(null)).toEqual({ fields: [], tables: [], objects: [] })
  })
})
