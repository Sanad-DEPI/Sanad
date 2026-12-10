import { describe, expect, it } from 'vitest'
import { ruleActions } from '../lib/ruleSet'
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

  it('reads the backend weight field names without duplicating them as extras', () => {
    const set = normalizeRuleSet({
      id: 'r5',
      weightFinancial: 0.35,
      weightSocial: 0.25,
      weightHealth: 0.25,
      weightEducation: 0.15,
      pointTablesJson: '{}',
    })
    expect([
      set.financialWeight,
      set.socialWeight,
      set.healthWeight,
      set.educationWeight,
    ]).toEqual([0.35, 0.25, 0.25, 0.15])
    expect(set.extras).toEqual([])
  })

  it('turns an object of point tables into JSON text and tolerates missing fields', () => {
    const set = normalizeRuleSet({ id: 'r2', pointTables: { a: 1 } })
    expect(set.pointTablesJson).toBe('{"a":1}')
    expect(set.financialWeight).toBeNull()
    expect(set.status).toBe('PendingReview')
  })

  it('does not treat an active flag without governance records as usable', () => {
    expect(normalizeRuleSet({ id: 'r3', isActive: true }).status).toBe('NeedsGovernance')
  })

  it('derives Draft from an inactive backend rule set so the Auditor can review it', () => {
    const set = normalizeRuleSet({
      id: 'r6',
      isActive: false,
      reviewOutcome: null,
      activatedAt: null,
    })
    expect(set.status).toBe('PendingReview')
    expect(ruleActions('Auditor', set).review).toBe(true)
  })

  it('derives Active as soon as the Auditor-approved version is activated', () => {
    const set = normalizeRuleSet({
      id: 'r7',
      isActive: true,
      reviewOutcome: 'Approved',
      reviewedAt: '2026-12-01T10:00:00Z',
      activatedAt: '2026-12-01T10:00:00Z',
    })
    expect(set.status).toBe('Active')
    expect(ruleActions('Manager', set).edit).toBe(false)
  })

  it('recognizes a legacy approved version that has not yet been activated', () => {
    const set = normalizeRuleSet({
      id: 'r9',
      isActive: false,
      reviewOutcome: 'Approved',
      reviewedAt: '2026-12-01T10:00:00Z',
      approvedAt: '2026-12-02T10:00:00Z',
      activatedAt: null,
    })
    expect(set.status).toBe('PendingActivation')
    expect(ruleActions('Auditor', set)).toEqual({ edit: false, review: true, reject: true })
  })

  it('marks a deactivated, previously activated version as Previous', () => {
    expect(normalizeRuleSet({
      id: 'r8',
      isActive: false,
      reviewOutcome: 'Approved',
      reviewedAt: '2026-12-01T10:00:00Z',
      activatedAt: '2026-12-01T10:00:00Z',
    }).status).toBe('Previous')
  })

  it('treats an active rule set with the full governance history as Active', () => {
    expect(normalizeRuleSet({
      id: 'r4',
      isActive: true,
      reviewOutcome: 'Approved',
      reviewedAt: '2026-12-01T10:00:00Z',
      approvedAt: '2026-12-02T10:00:00Z',
      activatedAt: '2026-12-03T10:00:00Z',
    }).status).toBe('Active')
  })
})
