import { describe, expect, it } from 'vitest'
import { normalizeRuleSet } from './rules'

describe('normalizeRuleSet', () => {
  it('reads the brief\'s field names and keeps other scalar fields as extras', () => {
    const set = normalizeRuleSet({
      id: 'r1', status: 'Draft', financialWeight: 40, socialWeight: 30, healthWeight: 20, educationWeight: 10,
      povertyThreshold: 3500, waitLambda: 0.05, waitMaxDays: 180, pointTablesJson: '{"a":1}', createdAtUtc: '2026-12-01T00:00:00Z',
    })
    expect(set.financialWeight).toBe(40)
    expect(set.pointTablesJson).toBe('{"a":1}')
    expect(set.extras).toEqual([{ key: 'createdAtUtc', value: '2026-12-01T00:00:00Z' }])
  })

  it('turns an object of point tables into JSON text and tolerates missing fields', () => {
    const set = normalizeRuleSet({ id: 'r2', pointTables: { a: 1 } })
    expect(set.pointTablesJson).toBe('{"a":1}')
    expect(set.financialWeight).toBeNull()
    expect(set.status).toBeNull()
  })

  it('reads an isActive flag as the Active status', () => {
    expect(normalizeRuleSet({ id: 'r3', isActive: true }).status).toBe('Active')
  })
})
