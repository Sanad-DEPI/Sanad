import type { PayoutStatus } from '../../types/payout'

export type PayoutAction = 'authorize' | 'audit' | 'execute'

// Only the approved transitions are modelled:
// Requested -> Authorized (Manager), Authorized -> AuditApproved/Returned (Payout Auditor),
// AuditApproved -> Executed (Treasurer). Returned/Failed handling is UNRESOLVED, so no action.
export function getAvailableAction(role: string, status: PayoutStatus): PayoutAction | null {
  if (role === 'Manager' && status === 'Requested') return 'authorize'
  if (role === 'PayoutAuditor' && status === 'Authorized') return 'audit'
  if (role === 'Treasurer' && status === 'AuditApproved') return 'execute'
  return null
}
