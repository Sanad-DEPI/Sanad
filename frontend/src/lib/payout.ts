import { isGuid } from './guid'
import { parseAmount } from './amount'

// UNVERIFIED: payout status names are not in the upload. "Requested" comes from the controller's
// audit details, "Authorized" and "AuditApproved" from the brief; the rest are guesses. Every guess
// lives in this file, so a wrong name is a one-line fix. The server still decides every transition.

export const payoutStatusFilters = ['Requested', 'Authorized', 'AuditApproved', 'Executed', 'Returned', 'Failed'] as const

export const norm = (value: string | null | undefined) => (value ?? '').replace(/[\s_-]/g, '').toLowerCase()

/** Positions in the approval chain: Manager creates and authorizes, Auditor approves, Treasurer executes. */
export const workflowSteps = ['requested', 'authorized', 'auditApproved', 'executed'] as const
export type WorkflowStep = (typeof workflowSteps)[number]

export interface Stage {
  /** Index in workflowSteps the payout has reached, or null when the status is not recognised. */
  index: number | null
  /** Off-path states: returned by the Auditor, or failed at execution. */
  flag: 'returned' | 'failed' | null
}

export function payoutStage(status: string | null): Stage {
  const s = norm(status)
  if (!s) return { index: null, flag: null }
  if (s.includes('return')) return { index: 0, flag: 'returned' }
  if (s.includes('fail') && !s.includes('closure')) return { index: 2, flag: 'failed' }
  if (s === 'requested' || s === 'created' || s === 'pending') return { index: 0, flag: null }
  if (s === 'authorized') return { index: 1, flag: null }
  if (s === 'auditapproved' || s === 'approved') return { index: 2, flag: null }
  if (s === 'executed' || s === 'paid' || s === 'completed' || s.includes('closure')) return { index: 3, flag: null }
  return { index: null, flag: null }
}

export interface PayoutRoles {
  manager: boolean
  auditor: boolean
  treasurer: boolean
}

export interface PayoutActionSet {
  authorize: boolean
  auditApprove: boolean
  auditReturn: boolean
  execute: boolean
  fail: boolean
  retry: boolean
  reconcile: boolean
}

/**
 * Which actions the UI offers. It follows the chain in the brief and hides everything else, so a
 * payout in the wrong state shows no button at all. UX only: the backend is authoritative.
 * The reconcile action is offered only when the API itself says closure reconciliation is required.
 */
export function payoutActions(roles: PayoutRoles, payout: { status: string | null; closureReconciliationRequired: boolean }): PayoutActionSet {
  const { index, flag } = payoutStage(payout.status)
  const awaitingAuthorization = index === 0
  const awaitingAudit = index === 1 && flag === null
  const awaitingExecution = index === 2 && flag === null
  const failed = flag === 'failed'
  return {
    authorize: roles.manager && awaitingAuthorization,
    auditApprove: roles.auditor && awaitingAudit,
    auditReturn: roles.auditor && awaitingAudit,
    execute: roles.treasurer && awaitingExecution,
    fail: roles.treasurer && awaitingExecution,
    retry: roles.treasurer && failed,
    reconcile: roles.manager && payout.closureReconciliationRequired,
  }
}

export const hasAnyPayoutAction = (set: PayoutActionSet) => Object.values(set).some(Boolean)

/** The status filter a role starts on: its own work queue (brief 4.7 and 4.8). The Manager sees everything. */
export function defaultPayoutFilter(roles: PayoutRoles): string {
  if (roles.auditor) return 'Authorized'
  if (roles.treasurer) return 'AuditApproved'
  return ''
}

// Privacy (brief section 6): payout screens never show family identity. The API is meant to send only
// the anonymous case ID; this is a second guard in case an identity-like field ever appears.
const identityKey = /(family|national|phone|mobile|address|beneficiar|member|head|fullname)/i
export const isIdentityKey = (key: string) => identityKey.test(key)

export interface PayoutFormValues {
  caseId: string
  amount: string
  method: string
}

export type PayoutFormErrors = Partial<Record<keyof PayoutFormValues, 'caseRequired' | 'caseInvalid' | 'amountInvalid'>>

export function validatePayoutForm(values: PayoutFormValues): PayoutFormErrors {
  const errors: PayoutFormErrors = {}
  const caseId = values.caseId.trim()
  if (!caseId) errors.caseId = 'caseRequired'
  else if (!isGuid(caseId)) errors.caseId = 'caseInvalid'
  if (parseAmount(values.amount) === null) errors.amount = 'amountInvalid'
  return errors
}
