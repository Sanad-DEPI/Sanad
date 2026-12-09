import { describe, expect, it } from 'vitest'
import { defaultPayoutFilter, hasAnyPayoutAction, isIdentityKey, payoutActions, payoutStage, validatePayoutForm } from './payout'

const manager = { manager: true, auditor: false, treasurer: false }
const auditor = { manager: false, auditor: true, treasurer: false }
const treasurer = { manager: false, auditor: false, treasurer: true }
const p = (status: string | null, closureReconciliationRequired = false) => ({ status, closureReconciliationRequired })

describe('payoutStage', () => {
  it('places each status in the chain', () => {
    expect(payoutStage('Requested')).toEqual({ index: 0, flag: null })
    expect(payoutStage('Authorized')).toEqual({ index: 1, flag: null })
    expect(payoutStage('AuditApproved')).toEqual({ index: 2, flag: null })
    expect(payoutStage('Executed')).toEqual({ index: 3, flag: null })
  })
  it('marks returned and failed payouts as off-path', () => {
    expect(payoutStage('Returned')).toEqual({ index: 0, flag: 'returned' })
    expect(payoutStage('AuditReturned').flag).toBe('returned')
    expect(payoutStage('Failed')).toEqual({ index: 2, flag: 'failed' })
  })
  it('does not guess for unknown or missing statuses', () => {
    expect(payoutStage('Strange').index).toBeNull()
    expect(payoutStage(null).index).toBeNull()
  })
})

describe('payoutActions', () => {
  it('follows the chain: Manager authorizes, Auditor reviews, Treasurer executes', () => {
    expect(payoutActions(manager, p('Requested')).authorize).toBe(true)
    expect(payoutActions(manager, p('Returned')).authorize).toBe(true)
    expect(payoutActions(auditor, p('Authorized'))).toMatchObject({ auditApprove: true, auditReturn: true })
    expect(payoutActions(treasurer, p('AuditApproved'))).toMatchObject({ execute: true, fail: true, retry: false })
    expect(payoutActions(treasurer, p('Failed')).retry).toBe(true)
  })
  it('offers nothing in the wrong state', () => {
    expect(hasAnyPayoutAction(payoutActions(manager, p('Authorized')))).toBe(false)
    expect(hasAnyPayoutAction(payoutActions(auditor, p('Requested')))).toBe(false)
    expect(hasAnyPayoutAction(payoutActions(treasurer, p('Authorized')))).toBe(false)
    expect(hasAnyPayoutAction(payoutActions(treasurer, p('Executed')))).toBe(false)
    expect(hasAnyPayoutAction(payoutActions(manager, p('Mystery')))).toBe(false)
  })
  it('gives each role only its own actions', () => {
    expect(payoutActions(auditor, p('Requested')).authorize).toBe(false)
    expect(payoutActions(treasurer, p('Requested')).authorize).toBe(false)
    expect(payoutActions(manager, p('AuditApproved')).execute).toBe(false)
    expect(payoutActions(manager, p('Failed')).retry).toBe(false)
  })
  it('offers reconcile only to the Manager and only when the API says it is required', () => {
    expect(payoutActions(manager, p('Executed', true)).reconcile).toBe(true)
    expect(payoutActions(manager, p('Executed', false)).reconcile).toBe(false)
    expect(payoutActions(treasurer, p('Executed', true)).reconcile).toBe(false)
    expect(payoutActions(auditor, p('Executed', true)).reconcile).toBe(false)
  })
})

describe('defaultPayoutFilter', () => {
  it('starts each role on its own queue', () => {
    expect(defaultPayoutFilter(auditor)).toBe('Authorized')
    expect(defaultPayoutFilter(treasurer)).toBe('AuditApproved')
    expect(defaultPayoutFilter(manager)).toBe('')
  })
})

describe('isIdentityKey', () => {
  it('flags identity-like fields and keeps payout fields', () => {
    for (const key of ['familyName', 'headFullName', 'nationalId', 'phoneNumber', 'address', 'beneficiaryName', 'memberCount']) {
      expect(isIdentityKey(key)).toBe(true)
    }
    for (const key of ['caseId', 'amount', 'method', 'status', 'authorizedAtUtc', 'approverRole']) {
      expect(isIdentityKey(key)).toBe(false)
    }
  })
})

describe('validatePayoutForm', () => {
  const caseId = '3fa85f64-5717-4562-b3fc-2c963f66afa6'
  it('accepts a valid form, with or without a method', () => {
    expect(validatePayoutForm({ caseId, amount: '1500.50', method: '' })).toEqual({})
    expect(validatePayoutForm({ caseId, amount: '١٥٠٠', method: 'BankTransfer' })).toEqual({})
  })
  it('reports each problem', () => {
    expect(validatePayoutForm({ caseId: '', amount: '', method: '' })).toEqual({ caseId: 'caseRequired', amount: 'amountInvalid' })
    expect(validatePayoutForm({ caseId: 'x', amount: '0', method: '' })).toEqual({ caseId: 'caseInvalid', amount: 'amountInvalid' })
  })
})
