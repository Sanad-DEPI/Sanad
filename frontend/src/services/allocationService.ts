import { http } from './api'
import { staffPageSize } from './staffService'

/** POST /allocations/run. The result DTO is not in the upload, so it is returned as received. */
export function runAllocations(): Promise<unknown> {
  return http.post('/allocations/run')
}

/** GET /allocations?caseId=&page=&pageSize=. Rows are shown as returned (AllocationDto is not in the upload). */
export function listAllocations(caseId: string, page: number): Promise<unknown[]> {
  const params: Record<string, string | number> = { page, pageSize: staffPageSize }
  if (caseId) params.caseId = caseId
  return http.get<unknown[]>('/allocations', params)
}

/** POST /allocations/cases/{caseId}/release answers the number of release rows written (0 when nothing remained). */
export function releaseCaseAllocations(caseId: string): Promise<number> {
  return http.post<number>(`/allocations/cases/${caseId}/release`)
}

/**
 * POST /need-purchases/needs/{needId}. CreateNeedPurchaseRequest is not in the upload, so an empty
 * object is sent; the purchase DTO that comes back is shown as returned.
 */
export function requestNeedPurchase(needId: string): Promise<unknown> {
  return http.post(`/need-purchases/needs/${needId}`, {})
}

/**
 * POST /need-purchases/{purchaseId}/complete (Treasurer). The controller reads request.Reference, so
 * the body is { reference }. The purchase DTO that comes back is shown as returned.
 */
export function completeNeedPurchase(purchaseId: string, reference: string): Promise<unknown> {
  return http.post(`/need-purchases/${purchaseId}/complete`, { reference })
}
