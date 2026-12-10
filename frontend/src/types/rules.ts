import { asRecord, num, str } from '../lib/dto'
import { scalarFields, type FieldEntry } from '../lib/genericFields'

// Normalize the scoring-rule DTO and derive lifecycle status from its persisted review/activation fields.
export interface RuleSet {
  id: string
  name: string | null
  version: number | null
  status: string | null
  reviewOutcome: string | null
  reviewComment: string | null
  financialWeight: number | null
  socialWeight: number | null
  healthWeight: number | null
  educationWeight: number | null
  povertyThreshold: number | null
  waitLambda: number | null
  waitMaxDays: number | null
  pointTablesJson: string
  /** Other scalar fields (dates, who reviewed, ...), shown as returned with humanized labels. */
  extras: FieldEntry[]
}

const shown = [
  'id', 'name', 'title', 'version', 'versionNumber', 'status', 'state', 'reviewOutcome', 'reviewDecision',
  'reviewComment', 'reviewComments', 'reviewNote', 'financialWeight', 'weightFinancial',
  'socialWeight', 'weightSocial', 'healthWeight', 'weightHealth', 'educationWeight', 'weightEducation',
  'povertyThreshold', 'waitLambda', 'waitMaxDays', 'pointTablesJson', 'isActive',
]

export function normalizeRuleSet(raw: unknown): RuleSet {
  const r = asRecord(raw)
  const tables = r.pointTablesJson ?? r.pointTables
  const reviewOutcome = str(r, ['reviewOutcome', 'reviewDecision'])
  const hasCompletedReview =
    reviewOutcome?.toLowerCase() === 'approved' &&
    r.reviewedAt != null &&
    r.activatedAt != null
  const status =
    r.isActive === true
      ? hasCompletedReview ? 'Active' : 'NeedsGovernance'
      : r.activatedAt != null
        ? 'Previous'
        : reviewOutcome?.toLowerCase() === 'approved' && r.reviewedAt != null
          ? 'PendingActivation'
        : reviewOutcome?.toLowerCase() === 'rejected'
          ? 'Rejected'
          : str(r, ['status', 'state']) ?? 'PendingReview'
  return {
    id: String(r.id ?? ''),
    name: str(r, ['name', 'title']),
    version: num(r, ['version', 'versionNumber']),
    status,
    reviewOutcome,
    reviewComment: str(r, ['reviewComment', 'reviewComments', 'reviewNote']),
    financialWeight: num(r, ['financialWeight', 'weightFinancial']),
    socialWeight: num(r, ['socialWeight', 'weightSocial']),
    healthWeight: num(r, ['healthWeight', 'weightHealth']),
    educationWeight: num(r, ['educationWeight', 'weightEducation']),
    povertyThreshold: num(r, ['povertyThreshold']),
    waitLambda: num(r, ['waitLambda']),
    waitMaxDays: num(r, ['waitMaxDays']),
    pointTablesJson: typeof tables === 'string' ? tables : tables && typeof tables === 'object' ? JSON.stringify(tables) : '',
    extras: scalarFields(r, shown),
  }
}
