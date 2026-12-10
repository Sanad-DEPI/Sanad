import { downloadBlob, http } from './api'
import { familyBody, memberBody, type HeadValues, type MemberValues } from '../lib/familyForm'
import { surveyRequestBody, type SurveyValues } from '../lib/survey'
import {
  normalizeCase,
  normalizeCaseDetail,
  normalizeDocument,
  normalizeFamily,
  normalizeMember,
  type CaseDetail,
  type CaseDocument,
  type CaseItem,
  type Family,
  type FamilyMember,
} from '../types/beneficiary'

export const documentTypes = ['ID', 'BirthCert', 'Income', 'Medical', 'Housing'] as const
export type DocumentType = (typeof documentTypes)[number]

/**
 * Swagger describes the upload as "one PDF, JPG or PNG proof, up to 5 MB". The controller's request
 * cap is 6 MB, which only leaves room for the form overhead, so the user-facing limit is 5 MB.
 */
export const maxUploadBytes = 5 * 1024 * 1024

/** File types the backend accepts for proofs (also used for the file picker's `accept`). */
export const acceptedUploadTypes = '.pdf,.jpg,.jpeg,.png'

export async function createFamily(head: HeadValues, members: MemberValues[]): Promise<Family> {
  return normalizeFamily(await http.post('/families', familyBody(head, members)))
}

export async function getMyFamily(): Promise<Family> {
  return normalizeFamily(await http.get('/families/me'))
}

export async function addFamilyMember(values: MemberValues): Promise<FamilyMember> {
  return normalizeMember(await http.post('/families/me/members', memberBody(values)))
}

export async function listMyCases(): Promise<CaseItem[]> {
  const list = await http.get<unknown[]>('/cases/me')
  return list.map(normalizeCase)
}

export async function getCase(caseId: string): Promise<CaseDetail> {
  return normalizeCaseDetail(await http.get(`/cases/${caseId}`))
}

/** Creates a draft with the backend's wrapped survey request body. */
export async function createCase(values: SurveyValues): Promise<CaseDetail> {
  return normalizeCaseDetail(await http.post('/cases', surveyRequestBody(values)))
}

export async function updateSurvey(caseId: string, values: SurveyValues): Promise<CaseDetail> {
  return normalizeCaseDetail(await http.put(`/cases/${caseId}/survey`, surveyRequestBody(values)))
}

export async function submitCase(caseId: string): Promise<CaseDetail> {
  return normalizeCaseDetail(await http.post(`/cases/${caseId}/submit`))
}

export async function returnCaseToDraft(caseId: string): Promise<CaseDetail> {
  return normalizeCaseDetail(await http.post(`/cases/${caseId}/return-to-draft`))
}

/** CaseDecisionRequest carries a single `comment`. */
export async function withdrawCase(caseId: string, comment: string): Promise<CaseDetail> {
  return normalizeCaseDetail(await http.post(`/cases/${caseId}/withdraw`, { comment }))
}

export async function listDocuments(caseId: string): Promise<CaseDocument[]> {
  const list = await http.get<unknown[]>(`/documents/cases/${caseId}`)
  return list.map(normalizeDocument)
}

export interface UploadInput {
  type: DocumentType
  file: File
  familyMemberId?: string
  replacesDocumentId?: string
}

/** Multipart fields match the controller: type, file, familyMemberId?, replacesDocumentId?. */
export async function uploadDocument(caseId: string, input: UploadInput): Promise<CaseDocument> {
  const form = new FormData()
  form.append('type', input.type)
  form.append('file', input.file)
  if (input.familyMemberId) form.append('familyMemberId', input.familyMemberId)
  if (input.replacesDocumentId) form.append('replacesDocumentId', input.replacesDocumentId)
  return normalizeDocument(await http.upload(`/documents/cases/${caseId}`, form))
}

export async function deleteDocument(documentId: string): Promise<void> {
  await http.delete<boolean>(`/documents/${documentId}`)
}

export function downloadDocument(documentId: string) {
  return downloadBlob(`/documents/${documentId}/file`)
}
