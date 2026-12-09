import type { ApiResponse } from '../types/api'
import type { CreateNeedRequest, PartialAssistanceRequest, ReviewerNeed, SpecificNeed } from '../types/needs'
import { api } from './api'
import { unwrapApiResponse } from './apiResponse'

export async function listNeeds(caseId: string): Promise<SpecificNeed[]> {
  const { data } = await api.get<ApiResponse<SpecificNeed[]>>(`/needs/cases/${caseId}`)
  return unwrapApiResponse(data, 'تعذر تحميل الاحتياجات.')
}

export async function createNeed(caseId: string, request: CreateNeedRequest): Promise<SpecificNeed> {
  const { data } = await api.post<ApiResponse<SpecificNeed>>(`/needs/cases/${caseId}`, request)
  return unwrapApiResponse(data, 'تعذر حفظ الاحتياج.')
}

export async function listNeedsForReview(caseId: string): Promise<ReviewerNeed[]> {
  const { data } = await api.get<ApiResponse<ReviewerNeed[]>>(`/needs/cases/${caseId}/review`)
  return unwrapApiResponse(data, 'تعذر تحميل الاحتياجات.')
}

export async function recordPartialAssistance(
  id: string,
  request: PartialAssistanceRequest,
): Promise<ReviewerNeed> {
  const { data } = await api.put<ApiResponse<ReviewerNeed>>(`/needs/${id}/partial-assistance`, request)
  return unwrapApiResponse(data, 'تعذر حفظ القرار.')
}