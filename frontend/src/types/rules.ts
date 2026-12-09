import { asRecord, num, str } from '../lib/dto'
import { scalarFields, type FieldEntry } from '../lib/genericFields'

// ScoringRuleSetDto was not in the upload. The field names for the weights and parameters come from
// the brief ("financial, social, health, and education weights, povertyThreshold, waitLambda,
// waitMaxDays, pointTablesJson"); the statuses Draft / Approved / Active come from the controller's
// audit details; everything else is read tolerantly. Fix any mismatch in this normalizer only.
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
  'reviewComment', 'reviewComments', 'reviewNote', 'financialWeight', 'socialWeight', 'healthWeight', 'educationWeight',
  'povertyThreshold', 'waitLambda', 'waitMaxDays', 'pointTablesJson', 'isActive',
]

export function normalizeRuleSet(raw: unknown): RuleSet {
  const r = asRecord(raw)
  const tables = r.pointTablesJson ?? r.pointTables
  return {
    id: String(r.id ?? ''),
    name: str(r, ['name', 'title']),
    version: num(r, ['version', 'versionNumber']),
    status: str(r, ['status', 'state']) ?? (r.isActive === true ? 'Active' : null),
    reviewOutcome: str(r, ['reviewOutcome', 'reviewDecision']),
    reviewComment: str(r, ['reviewComment', 'reviewComments', 'reviewNote']),
    financialWeight: num(r, ['financialWeight']),
    socialWeight: num(r, ['socialWeight']),
    healthWeight: num(r, ['healthWeight']),
    educationWeight: num(r, ['educationWeight']),
    povertyThreshold: num(r, ['povertyThreshold']),
    waitLambda: num(r, ['waitLambda']),
    waitMaxDays: num(r, ['waitMaxDays']),
    pointTablesJson: typeof tables === 'string' ? tables : tables && typeof tables === 'object' ? JSON.stringify(tables) : '',
    extras: scalarFields(r, shown),
  }
}
