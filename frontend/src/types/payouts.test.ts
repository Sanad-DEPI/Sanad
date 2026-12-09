import { describe, expect, it } from 'vitest'
import { normalizePayout } from './payouts'

describe('normalizePayout', () => {
  it('reads the anonymous case id, amount, method, status and reference', () => {
    const payout = normalizePayout({ id: 'p1', caseId: 'c1', amount: 900, method: 'BankTransfer', status: 'Executed', transferReference: 'TX-1', createdAtUtc: '2026-03-10T08:00:00Z' })
    expect(payout).toMatchObject({ id: 'p1', caseId: 'c1', amount: 900, method: 'BankTransfer', status: 'Executed', transferReference: 'TX-1' })
    expect(payout.closureReconciliationRequired).toBe(false)
  })
  it('never carries identity-like fields, in the extras or in the history', () => {
    const payout = normalizePayout({
      id: 'p1', caseId: 'c1', amount: 5, status: 'Authorized', headFullName: 'Ali', nationalId: '123', familyPhone: '01', authorizedBy: 'manager@x',
      approvalHistory: [{ step: 'Authorized', atUtc: '2026-03-10', beneficiaryName: 'Ali' }],
    })
    const keys = [...payout.extra.map((f) => f.key), ...payout.history.flat().map((f) => f.key)]
    expect(keys).toContain('authorizedBy')
    expect(keys).toContain('step')
    for (const hidden of ['headFullName', 'nationalId', 'familyPhone', 'beneficiaryName']) expect(keys).not.toContain(hidden)
  })
  it('reads approval history from the first known array name', () => {
    expect(normalizePayout({ history: [{ step: 'a' }, { step: 'b' }] }).history).toHaveLength(2)
    expect(normalizePayout({ id: 'p' }).history).toEqual([])
  })
  it('detects a required closure reconciliation from a flag or from the status', () => {
    expect(normalizePayout({ id: 'p', status: 'Executed', closureReconciliationRequired: true }).closureReconciliationRequired).toBe(true)
    expect(normalizePayout({ id: 'p', status: 'ClosureFailed' }).closureReconciliationRequired).toBe(true)
    expect(normalizePayout({ id: 'p', status: 'Executed' }).closureReconciliationRequired).toBe(false)
  })
  it('tolerates an empty or odd body', () => {
    expect(normalizePayout(null).id).toBe('')
    expect(normalizePayout('x').amount).toBeNull()
  })
})
