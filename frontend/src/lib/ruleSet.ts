import type { RuleSet } from '../types/rules'

export const weightNames = ['financialWeight', 'socialWeight', 'healthWeight', 'educationWeight'] as const
export const numberNames = ['povertyThreshold', 'waitLambda', 'waitMaxDays'] as const

/** Form state: everything is typed text until validated. */
export interface RuleValues {
  financialWeight: string
  socialWeight: string
  healthWeight: string
  educationWeight: string
  povertyThreshold: string
  waitLambda: string
  waitMaxDays: string
  pointTablesJson: string
}

export type RuleProblem = 'required' | 'invalidNumber' | 'invalidInteger' | 'invalidJson' | 'weightTotal'
export type RuleErrors = Partial<Record<keyof RuleValues | 'weightTotal', RuleProblem>>

/**
 * UNVERIFIED: the upload does not say whether the four weights add up to 1 or to 100, so both are
 * accepted here. The server's own validation is always shown too. Change this list once confirmed.
 */
export const acceptedWeightTotals = [1, 100]

export const emptyRule = (): RuleValues => ({
  financialWeight: '', socialWeight: '', healthWeight: '', educationWeight: '',
  povertyThreshold: '', waitLambda: '', waitMaxDays: '', pointTablesJson: '',
})

const arabicIndic = '٠١٢٣٤٥٦٧٨٩'

/** Parses a typed non-negative decimal (Arabic-Indic digits accepted). Zero is allowed. */
export function parseDecimal(input: string): number | null {
  const normalized = input
    .trim()
    .replace(/[٠-٩]/g, (digit) => String(arabicIndic.indexOf(digit)))
    .replace(/٫/g, '.')
  if (!/^\d+(\.\d+)?$/.test(normalized)) return null
  return Number(normalized)
}

export function weightTotal(values: RuleValues): number | null {
  let total = 0
  for (const name of weightNames) {
    const value = parseDecimal(values[name])
    if (value === null) return null
    total += value
  }
  return Math.round(total * 1_000_000) / 1_000_000
}

export const isWeightTotalAccepted = (total: number) => acceptedWeightTotals.includes(total)

/** Local checks before the request; the backend's own validation messages are still shown. */
export function validateRule(values: RuleValues): RuleErrors {
  const errors: RuleErrors = {}
  for (const name of [...weightNames, 'povertyThreshold', 'waitLambda'] as const) {
    if (!values[name].trim()) errors[name] = 'required'
    else if (parseDecimal(values[name]) === null) errors[name] = 'invalidNumber'
  }
  if (!values.waitMaxDays.trim()) errors.waitMaxDays = 'required'
  else {
    const days = parseDecimal(values.waitMaxDays)
    if (days === null || !Number.isInteger(days)) errors.waitMaxDays = 'invalidInteger'
  }
  const total = weightTotal(values)
  if (total !== null && !isWeightTotalAccepted(total)) errors.weightTotal = 'weightTotal'
  if (!values.pointTablesJson.trim()) errors.pointTablesJson = 'required'
  else {
    try {
      JSON.parse(values.pointTablesJson)
    } catch {
      errors.pointTablesJson = 'invalidJson'
    }
  }
  return errors
}

/** Request body for POST / PUT /scoring/rule-sets. The property names follow the brief. */
export function ruleToBody(values: RuleValues) {
  return {
    financialWeight: parseDecimal(values.financialWeight),
    socialWeight: parseDecimal(values.socialWeight),
    healthWeight: parseDecimal(values.healthWeight),
    educationWeight: parseDecimal(values.educationWeight),
    povertyThreshold: parseDecimal(values.povertyThreshold),
    waitLambda: parseDecimal(values.waitLambda),
    waitMaxDays: parseDecimal(values.waitMaxDays),
    pointTablesJson: values.pointTablesJson.trim(),
  }
}

const text = (value: number | null) => (value === null ? '' : String(value))

export function ruleToValues(set: RuleSet): RuleValues {
  return {
    financialWeight: text(set.financialWeight),
    socialWeight: text(set.socialWeight),
    healthWeight: text(set.healthWeight),
    educationWeight: text(set.educationWeight),
    povertyThreshold: text(set.povertyThreshold),
    waitLambda: text(set.waitLambda),
    waitMaxDays: text(set.waitMaxDays),
    pointTablesJson: set.pointTablesJson,
  }
}

const norm = (value: string | null) => (value ?? '').replace(/[\s_-]/g, '').toLowerCase()

export const isActiveRule = (set: RuleSet) => norm(set.status) === 'active'

export interface RuleActions {
  edit: boolean
  review: boolean
  approve: boolean
  activate: boolean
  /** Approve is offered, but no Auditor approval is on record yet: the server decides. */
  approveWithoutReview: boolean
}

/**
 * What each role may do with a rule set in its current state (workflow: Manager drafts -> Auditor
 * reviews -> Manager approves -> Manager activates). Auditors get review only; Managers never get
 * review. This is UX only: the backend enforces the workflow, including "activation needs both the
 * Auditor review and the Manager approval".
 */
export function ruleActions(role: 'Manager' | 'Auditor', set: RuleSet): RuleActions {
  const status = norm(set.status)
  const outcome = norm(set.reviewOutcome)
  const draft = status === 'draft'
  const manager = role === 'Manager'
  return {
    edit: manager && draft,
    review: !manager && draft,
    approve: manager && draft && outcome !== 'rejected',
    activate: manager && status === 'approved',
    approveWithoutReview: manager && draft && outcome !== 'rejected' && outcome !== 'approved',
  }
}

/** Display title: the name when the API sends one, else the version, else a short id. */
export function ruleTitle(set: RuleSet, fallback: (version: number) => string, idFallback: string): string {
  if (set.name) return set.name
  if (set.version !== null) return fallback(set.version)
  return idFallback
}

export const reviewOutcomes = { approve: 'Approved', reject: 'Rejected' } as const
export type ReviewOutcome = (typeof reviewOutcomes)[keyof typeof reviewOutcomes]
