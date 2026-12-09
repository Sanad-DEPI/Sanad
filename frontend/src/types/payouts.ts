import { asRecord, num, str, type Dto } from '../lib/dto'
import { scalarFields, type FieldEntry } from '../lib/genericFields'
import { isIdentityKey, norm } from '../lib/payout'

// PayoutDto is not in the upload. Every field-name guess is in this file; the pages only use Payout.

export interface Payout {
  id: string
  caseId: string | null
  amount: number | null
  currency: string | null
  method: string | null
  status: string | null
  createdAtUtc: string | null
  transferReference: string | null
  failureReason: string | null
  /** True when the API says the case closure of an executed final payout still has to be reconciled. */
  closureReconciliationRequired: boolean
  /** Approval history rows (scalar fields only, identity-like fields removed). */
  history: FieldEntry[][]
  /** Everything else the API returned, minus identity-like fields. Not shown to the Treasurer. */
  extra: FieldEntry[]
}

const reconcileFlags = ['closureReconciliationRequired', 'requiresClosureReconciliation', 'reconciliationRequired', 'needsReconciliation', 'closureFailed']
const historyNames = ['approvalHistory', 'approvals', 'history', 'events', 'timeline', 'workflowHistory']
const known = new Set([
  'id', 'payoutId', 'caseId', 'caseReference', 'amount', 'currency', 'method', 'payoutMethod', 'status',
  'createdAtUtc', 'createdAt', 'transferReference', 'reference', 'failureReason', 'reason',
  ...reconcileFlags,
])

function flag(record: Dto, names: string[]): boolean {
  return names.some((name) => record[name] === true)
}

function historyOf(record: Dto): FieldEntry[][] {
  for (const name of historyNames) {
    const value = record[name]
    if (Array.isArray(value)) {
      return value.map((item) => scalarFields(item).filter((field) => !isIdentityKey(field.key))).filter((row) => row.length > 0)
    }
  }
  return []
}

export function normalizePayout(raw: unknown): Payout {
  const r = asRecord(raw)
  const status = str(r, ['status'])
  const closureByStatus = norm(status).includes('closurefailed') || norm(status).includes('reconciliationrequired')
  return {
    id: String(r.id ?? r.payoutId ?? ''),
    caseId: str(r, ['caseId', 'caseReference']),
    amount: num(r, ['amount']),
    currency: str(r, ['currency']),
    method: str(r, ['method', 'payoutMethod']),
    status,
    createdAtUtc: str(r, ['createdAtUtc', 'createdAt']),
    transferReference: str(r, ['transferReference', 'reference']),
    failureReason: str(r, ['failureReason', 'reason']),
    closureReconciliationRequired: flag(r, reconcileFlags) || closureByStatus,
    history: historyOf(r),
    extra: scalarFields(r, Array.from(known)).filter((field) => !isIdentityKey(field.key)),
  }
}
