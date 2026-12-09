import { describe, expect, it } from 'vitest'
import { normalizeOfficerNeed, normalizeReviewerNeed } from './staff'

describe('staff need normalizers', () => {
  it('gives the Field Officer price and funding as read-only values', () => {
    const need = normalizeOfficerNeed({ id: 'n1', description: 'Wheelchair', category: 'Medical', estimatedPrice: 4500, fundedAmount: 1000, status: 'PartiallyFunded' })
    expect(need.estimatedPrice).toBe(4500)
    expect(need.fundedAmount).toBe(1000)
    expect(need.status).toBe('PartiallyFunded')
  })

  it('never carries price, funded amount or funding status into the reviewer need', () => {
    const need = normalizeReviewerNeed({
      id: 'n1',
      description: 'Wheelchair',
      category: 'Medical',
      estimatedPrice: 4500,
      fundedAmount: 1000,
      status: 'PartiallyFunded',
      fundingStatus: 'Funded',
      isPartialAssistanceSuitable: true,
      partialAssistanceReason: 'Family can pay part',
    })
    expect(Object.keys(need).sort()).toEqual(['category', 'description', 'id', 'partialReason', 'partialSuitable'])
    expect(JSON.stringify(need)).not.toMatch(/4500|1000|Funded/)
    expect(need.partialSuitable).toBe(true)
    expect(need.partialReason).toBe('Family can pay part')
  })

  it('treats a missing partial-assistance decision as undecided', () => {
    expect(normalizeReviewerNeed({ id: 'n2', description: 'Heater' }).partialSuitable).toBeNull()
  })
})
