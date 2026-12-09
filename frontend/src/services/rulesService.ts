import { http } from './api'
import { toApiError } from './errors'
import { ruleToBody, type ReviewOutcome, type RuleValues } from '../lib/ruleSet'
import { normalizeRuleSet, type RuleSet } from '../types/rules'

export async function listRuleSets(): Promise<RuleSet[]> {
  const list = await http.get<unknown[]>('/scoring/rule-sets')
  return list.map(normalizeRuleSet)
}

/** The active rule set, or `{ ruleSet: null }` when none is active (the endpoint answers 404 then). Wrapped so a page can tell "loaded, none" from "not loaded". */
export async function getActiveRuleSet(): Promise<{ ruleSet: RuleSet | null }> {
  try {
    return { ruleSet: normalizeRuleSet(await http.get('/scoring/rule-sets/active')) }
  } catch (reason) {
    if (toApiError(reason).status === 404) return { ruleSet: null }
    throw reason
  }
}

/** There is no GET-by-id endpoint, so the detail pages find a set in the list. */
export async function findRuleSet(id: string): Promise<{ ruleSet: RuleSet | null }> {
  return { ruleSet: (await listRuleSets()).find((set) => set.id === id) ?? null }
}

export async function createRuleSet(values: RuleValues): Promise<RuleSet> {
  return normalizeRuleSet(await http.post('/scoring/rule-sets', ruleToBody(values)))
}

export async function updateRuleSet(id: string, values: RuleValues): Promise<RuleSet> {
  return normalizeRuleSet(await http.put(`/scoring/rule-sets/${id}`, ruleToBody(values)))
}

/** Auditor only. Body { outcome, comment } is UNVERIFIED (ReviewScoringRuleSetRequest is not in the upload). */
export async function reviewRuleSet(id: string, outcome: ReviewOutcome, comment: string): Promise<RuleSet> {
  const body: Record<string, string> = { outcome }
  if (comment) body.comment = comment
  return normalizeRuleSet(await http.post(`/scoring/rule-sets/${id}/review`, body))
}

export async function approveRuleSet(id: string): Promise<RuleSet> {
  return normalizeRuleSet(await http.post(`/scoring/rule-sets/${id}/approve`))
}

/** The controller reads `ConfirmActivation == true`, so the body is { confirmActivation: true }. */
export async function activateRuleSet(id: string): Promise<RuleSet> {
  return normalizeRuleSet(await http.post(`/scoring/rule-sets/${id}/activate`, { confirmActivation: true }))
}
