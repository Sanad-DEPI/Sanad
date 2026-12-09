import type { CaseApproval, CaseDocument } from '../types/beneficiary'

// Approval steps and decisions sent to POST /cases/{id}/approvals as { step, decision, comment }.
// The two step names come from the brief. The decision values are UNVERIFIED (the request
// DTO was not in the upload): the audit comment in the controller says "approved/rejected".
export const approvalSteps = {
  documentVerification: 'DocumentVerification',
  fieldAssessment: 'FieldAssessment',
  eligibility: 'Eligibility',
} as const

export type ApprovalStep = (typeof approvalSteps)[keyof typeof approvalSteps]

export const approvalDecisions = { approve: 'Approved', reject: 'Rejected' } as const
export type ApprovalDecision = (typeof approvalDecisions)[keyof typeof approvalDecisions]

const norm = (value: string | null) => (value ?? '').replace(/[\s_-]/g, '').toLowerCase()

/** The recorded decision for a step, or null when nobody has decided it yet. */
export function recordedDecision(approvals: CaseApproval[], step: ApprovalStep): string | null {
  const found = approvals.find((approval) => norm(approval.step) === norm(step) && approval.decision)
  return found?.decision ?? null
}

/**
 * The step can be recorded only while the case waits for review and nobody has decided
 * the step yet. The backend still checks the actor's role, step order and predecessors.
 */
export function canRecordStep(status: string | null, approvals: CaseApproval[], step: ApprovalStep): boolean {
  return norm(status) === 'pendingreview' && recordedDecision(approvals, step) === null
}

/** Field Officer may edit the survey while PendingReview and before the field assessment is approved. */
export function canFieldOfficerEditSurvey(status: string | null, approvals: CaseApproval[]): boolean {
  if (norm(status) !== 'pendingreview') return false
  return norm(recordedDecision(approvals, approvalSteps.fieldAssessment)) !== 'approved'
}

/** Documents that are not verified yet; the reviewer page uses it for a hint before the case step is recorded. */
export const unresolvedCount = (docs: CaseDocument[]) => docs.filter((doc) => (doc.status ?? '').toLowerCase() !== 'verified').length
