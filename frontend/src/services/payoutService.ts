import { http } from './api'
import { staffPageSize } from './staffService'
import { normalizePayout, type Payout } from '../types/payouts'

// Request bodies are UNVERIFIED where noted (the request DTOs are not in the upload). The controller
// shows that fail, retry and reconcile-closure take NO body, so nothing is sent for them.

export async function listPayouts(status: string, page: number): Promise<Payout[]> {
  const params: Record<string, string | number> = { page, pageSize: staffPageSize }
  if (status) params.status = status
  const list = await http.get<unknown[]>('/payouts', params)
  return list.map(normalizePayout)
}

export async function getPayout(id: string): Promise<Payout> {
  return normalizePayout(await http.get(`/payouts/${id}`))
}

export interface CreatePayoutInput {
  caseId: string
  amount: number
  method: string
}

/** UNVERIFIED body: { caseId, amount, method? }. */
export async function createPayout(input: CreatePayoutInput): Promise<Payout> {
  const body: Record<string, unknown> = { caseId: input.caseId, amount: input.amount }
  if (input.method) body.method = input.method
  return normalizePayout(await http.post('/payouts', body))
}

const withComment = (comment: string) => (comment ? { comment } : {})

/** UNVERIFIED body: { comment? } (the controller accepts a missing body). */
export async function authorizePayout(id: string, comment: string): Promise<Payout> {
  return normalizePayout(await http.post(`/payouts/${id}/authorize`, withComment(comment)))
}

/** UNVERIFIED body: { comment? }. */
export async function approvePayoutAudit(id: string, comment: string): Promise<Payout> {
  return normalizePayout(await http.post(`/payouts/${id}/audit/approve`, withComment(comment)))
}

/** UNVERIFIED body: { comment }. The brief requires a reason when returning to the Manager. */
export async function returnPayoutAudit(id: string, comment: string): Promise<Payout> {
  return normalizePayout(await http.post(`/payouts/${id}/audit/return`, { comment }))
}

/** UNVERIFIED body: { transferReference } (ExecutePayoutRequest is not in the upload). */
export async function executePayout(id: string, transferReference: string): Promise<Payout> {
  return normalizePayout(await http.post(`/payouts/${id}/execute`, { transferReference }))
}

/** The controller binds no body here, so the brief's "with a reason" cannot be sent. */
export async function failPayout(id: string): Promise<Payout> {
  return normalizePayout(await http.post(`/payouts/${id}/fail`))
}

export async function retryPayout(id: string): Promise<Payout> {
  return normalizePayout(await http.post(`/payouts/${id}/retry`))
}

/** Retries only the case-closure step of an executed final payout; the transfer is never run again. */
export async function reconcilePayoutClosure(id: string): Promise<Payout> {
  return normalizePayout(await http.post(`/payouts/${id}/reconcile-closure`))
}
