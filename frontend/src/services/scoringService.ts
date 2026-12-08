import type { ApiResponse } from '../types/api'
import type { CreateScoringRuleSetRequest, ScoringRuleSet } from '../types/scoring'
import { api } from './api'

export async function listRuleSets(): Promise<ScoringRuleSet[]> {
  const { data } = await api.get<ApiResponse<ScoringRuleSet[]>>('/scoring/rule-sets')
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر تحميل قواعد التقييم.')
  }
  return data.data
}

export async function createRuleSet(request: CreateScoringRuleSetRequest): Promise<ScoringRuleSet> {
  const { data } = await api.post<ApiResponse<ScoringRuleSet>>('/scoring/rule-sets', request)
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر حفظ قواعد التقييم.')
  }
  return data.data
}

export async function reviewRuleSet(
  id: string,
  outcome: string,
  comments: string,
): Promise<ScoringRuleSet> {
  const { data } = await api.post<ApiResponse<ScoringRuleSet>>(`/scoring/rule-sets/${id}/review`, {
    outcome,
    comments,
  })
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر تسجيل مراجعة المدقق.')
  }
  return data.data
}

export async function approveRuleSet(id: string): Promise<ScoringRuleSet> {
  const { data } = await api.post<ApiResponse<ScoringRuleSet>>(`/scoring/rule-sets/${id}/approve`)
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر اعتماد قواعد التقييم.')
  }
  return data.data
}

export async function activateRuleSet(id: string): Promise<ScoringRuleSet> {
  const { data } = await api.post<ApiResponse<ScoringRuleSet>>(`/scoring/rule-sets/${id}/activate`, {
    confirmActivation: true,
  })
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر تفعيل قواعد التقييم.')
  }
  return data.data
}
