import { asRecord, num, str } from '../lib/dto'
import { listOfRecords, scalarFields, type FieldEntry } from '../lib/genericFields'

// ScoreResultDto was not in the upload: names are read tolerantly. The brief only promises
// "score, priority band and eligibility recommendation". Fix guesses here only.
export interface ScoreResult {
  score: number | null
  priorityBand: string | null
  recommendation: string | null
  calculatedAtUtc: string | null
  /** Anything else the API sends about the result (rule-set version, reason...), shown as returned. */
  extras: FieldEntry[]
  breakdown: FieldEntry[][]
}

const known = [
  'score', 'totalScore', 'value', 'priorityBand', 'band', 'priority', 'eligibilityRecommendation', 'recommendation',
  'eligibility', 'calculatedAtUtc', 'createdAtUtc', 'calculatedAt', 'caseId', 'id',
]

export function normalizeScore(raw: unknown): ScoreResult {
  const r = asRecord(raw)
  return {
    score: num(r, ['score', 'totalScore', 'value']),
    priorityBand: str(r, ['priorityBand', 'band', 'priority']),
    recommendation: str(r, ['eligibilityRecommendation', 'recommendation', 'eligibility']),
    calculatedAtUtc: str(r, ['calculatedAtUtc', 'createdAtUtc', 'calculatedAt']),
    extras: scalarFields(r, known),
    breakdown: listOfRecords(r, ['breakdown', 'components', 'factors', 'details']),
  }
}
