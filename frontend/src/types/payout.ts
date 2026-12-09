export type PayoutStatus =
  | 'Requested'
  | 'Authorized'
  | 'AuditApproved'
  | 'Returned'
  | 'Executed'
  | 'Failed'

export type PayoutMethod = 'Bank' | 'Wallet' | 'Cash'

export type PayoutApprovalStep = 'ManagerAuthorize' | 'AuditorCheck' | 'TreasurerExecute'

export type PayoutApprovalDecision = 'Approved' | 'Returned'

export interface PayoutApproval {
  id: string
  step: PayoutApprovalStep
  actorId: string
  decision: PayoutApprovalDecision
  comment: string | null
  decidedAt: string
}

// Anonymous by design: only the Case ID is exposed, never family identity.
export interface Payout {
  id: string
  caseId: string
  amount: number
  status: PayoutStatus
  method: PayoutMethod
  reference: string | null
  isFinal?: boolean
  createdAt: string
  executedAt: string | null
  requiresReconciliation?: boolean
  reconciliationReason?: string | null
  reconciliationRequiredAt?: string | null
  approvals: PayoutApproval[]
}

export interface CreatePayoutInput {
  caseId: string
  amount: number
  method: PayoutMethod
  isFinal: boolean
}

export interface AllocationItem {
  id: string
  donationId: string
  caseId: string
  needId: string | null
  amount: number
  allocatedAt: string
}

export interface AllocationRunResult {
  allocationsCreated: number
  totalAllocated: number
  allocations: AllocationItem[]
}