import type { OfficerNeed } from '../types/staff'

const norm = (value: string | null) => (value ?? '').replace(/[\s_-]/g, '').toLowerCase()

/**
 * A need is "funded" when the backend says so (status) or its funded amount covers its price.
 * UNVERIFIED: need status names are not in the upload, so both signals are accepted. The server
 * still decides whether a purchase can be requested and refuses otherwise.
 */
export function isFundedNeed(need: OfficerNeed): boolean {
  const status = norm(need.status)
  if (status === 'funded' || status === 'fullyfunded') return true
  return need.estimatedPrice !== null && need.estimatedPrice > 0 && need.fundedAmount !== null && need.fundedAmount >= need.estimatedPrice
}

/** Any status that already mentions a purchase (requested, completed, ...) means no new request. */
export const hasPurchaseStarted = (need: OfficerNeed) => norm(need.status).includes('purchase')

export const canRequestPurchase = (need: OfficerNeed) => isFundedNeed(need) && !hasPurchaseStarted(need)
