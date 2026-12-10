import { downloadBlob, http } from './api'
import type { ApprovalDecision, ApprovalStep } from '../lib/approval'
import { parseAmount } from '../lib/amount'
import { normalizeCase, normalizeCaseDetail, normalizeDocument, type CaseDetail, type CaseDocument, type CaseItem } from '../types/beneficiary'
import { normalizeOfficerNeed, normalizeReviewerNeed, type OfficerNeed, type ReviewerNeed } from '../types/staff'
import { surveyRequestBody, type SurveyValues } from '../lib/survey'

export const staffPageSize = 20

/** Role-projected queue: the backend decides what each staff role may see (no status filter exists on the endpoint). */
export async function listStaffCases(page: number): Promise<CaseItem[]> {
  const list = await http.get<unknown[]>('/cases', { page, pageSize: staffPageSize })
  return list.map(normalizeCase)
}

export async function getStaffCase(caseId: string): Promise<CaseDetail> {
  return normalizeCaseDetail(await http.get(`/cases/${caseId}`))
}

/** Body { step, decision, comment } (CaseApprovalRequest). Decision values are UNVERIFIED. */
export async function recordApproval(caseId: string, step: ApprovalStep, decision: ApprovalDecision, comment: string): Promise<CaseDetail> {
  const body: Record<string, string> = { step, decision }
  if (comment) body.comment = comment
  return normalizeCaseDetail(await http.post(`/cases/${caseId}/approvals`, body))
}

/** Field Officer survey update after the visit (same endpoint and body as the beneficiary's). */
export async function updateSurveyAsOfficer(caseId: string, values: SurveyValues): Promise<CaseDetail> {
  return normalizeCaseDetail(await http.put(`/cases/${caseId}/survey`, surveyRequestBody(values)))
}

export async function listCaseDocuments(caseId: string): Promise<CaseDocument[]> {
  const list = await http.get<unknown[]>(`/documents/cases/${caseId}`)
  return list.map(normalizeDocument)
}

export async function verifyDocument(documentId: string): Promise<CaseDocument> {
  return normalizeDocument(await http.post(`/documents/${documentId}/verify`))
}

/** RejectDocumentRequest carries a single mandatory `reason`. */
export async function rejectDocument(documentId: string, reason: string): Promise<CaseDocument> {
  return normalizeDocument(await http.post(`/documents/${documentId}/reject`, { reason }))
}

export function openDocumentFile(documentId: string) {
  return downloadBlob(`/documents/${documentId}/file`)
}

export async function listOfficerNeeds(caseId: string): Promise<OfficerNeed[]> {
  const list = await http.get<unknown[]>(`/needs/cases/${caseId}`)
  return list.map(normalizeOfficerNeed)
}

export interface NewNeedInput {
  description: string
  category: string
  estimatedPrice: string
}

/** Body { description, category, estimatedPrice } as listed in the brief. Category format is UNVERIFIED (free text). */
export async function createNeed(caseId: string, input: NewNeedInput): Promise<OfficerNeed> {
  const price = parseAmount(input.estimatedPrice)
  if (price === null) throw new Error('invalid price')
  const body = { description: input.description.trim(), category: input.category.trim(), estimatedPrice: price }
  return normalizeOfficerNeed(await http.post(`/needs/cases/${caseId}`, body))
}

export async function listReviewerNeeds(caseId: string): Promise<ReviewerNeed[]> {
  const list = await http.get<unknown[]>(`/needs/cases/${caseId}/review`)
  return list.map(normalizeReviewerNeed)
}

/** "Records whether partial assistance is suitable for a need and why": body { isSuitable, reason } is UNVERIFIED. */
export async function recordPartialAssistance(needId: string, isSuitable: boolean, reason: string): Promise<ReviewerNeed> {
  return normalizeReviewerNeed(await http.put(`/needs/${needId}/partial-assistance`, { isSuitable, reason }))
}

export async function listFamilySummaries(page: number): Promise<unknown[]> {
  return http.get<unknown[]>('/families', { page, pageSize: staffPageSize })
}

export async function getFamilyRaw(familyId: string): Promise<unknown> {
  return http.get(`/families/${familyId}`)
}
