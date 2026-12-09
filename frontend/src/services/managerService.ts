import { http } from './api'
import { toApiError } from './errors'
import { normalizeScore, type ScoreResult } from '../types/manager'

/** GET /reports/dashboard?from=&to= (UTC, `from` inclusive, `to` exclusive). The DTO is read generically. */
export function getDashboard(range: { from?: string; to?: string }): Promise<unknown> {
  const params: Record<string, string> = {}
  if (range.from) params.from = range.from
  if (range.to) params.to = range.to
  return http.get('/reports/dashboard', params)
}

/** The latest score, or `{ score: null }` when the case has none yet (the endpoint answers 404 then). */
export async function getLatestScore(caseId: string): Promise<{ score: ScoreResult | null }> {
  try {
    return { score: normalizeScore(await http.get(`/scoring/cases/${caseId}/latest`)) }
  } catch (reason) {
    if (toApiError(reason).status === 404) return { score: null }
    throw reason
  }
}

/** Body { reason } (RecalculateScoreRequest). The field name is UNVERIFIED; the controller passes `Reason` on. */
export async function calculateScore(caseId: string, reason: string): Promise<ScoreResult> {
  return normalizeScore(await http.post(`/scoring/cases/${caseId}/calculate`, { reason }))
}

/** Body { reason } (DeactivateFamilyRequest; the reason is mandatory per the controller summary). */
export function deactivateFamily(familyId: string, reason: string): Promise<unknown> {
  return http.patch(`/families/${familyId}/deactivate`, { reason })
}

export function reactivateFamily(familyId: string): Promise<unknown> {
  return http.patch(`/families/${familyId}/reactivate`)
}
