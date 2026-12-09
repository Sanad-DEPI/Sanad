import type { ApiResponse } from '../types/api'
import type {
  AllocationItem,
  AllocationRunResult,
  CreatePayoutInput,
  Payout,
  PayoutStatus,
} from '../types/payout'
import { api } from './api'
import { unwrapApiResponse } from './apiResponse'

export async function listPayouts(status?: PayoutStatus): Promise<Payout[]> {
  const { data } = await api.get<ApiResponse<Payout[]>>('/payouts', {
    params: status ? { status, page: 1, pageSize: 50 } : { page: 1, pageSize: 50 },
  })
  return unwrapApiResponse(data, 'تعذر تحميل عمليات الصرف.')
}

export async function createPayout(input: CreatePayoutInput): Promise<Payout> {
  const { data } = await api.post<ApiResponse<Payout>>('/payouts', input)
  return unwrapApiResponse(data, 'تعذر إنشاء طلب الصرف.')
}

export async function authorizePayout(
  id: string,
  options?: { amount?: number; isFinal?: boolean },
): Promise<Payout> {
  const { data } = await api.post<ApiResponse<Payout>>(`/payouts/${id}/authorize`, options ?? {})
  return unwrapApiResponse(data, 'تعذر اعتماد عملية الصرف.')
}

export async function approvePayoutAudit(id: string, comment?: string): Promise<Payout> {
  const { data } = await api.post<ApiResponse<Payout>>(`/payouts/${id}/audit/approve`, {
    comment: comment?.trim() || null,
  })
  return unwrapApiResponse(data, 'تعذر الموافقة على عملية الصرف.')
}

export async function returnPayoutAudit(id: string, comment: string): Promise<Payout> {
  const { data } = await api.post<ApiResponse<Payout>>(`/payouts/${id}/audit/return`, {
    comment: comment.trim(),
  })
  return unwrapApiResponse(data, 'تعذر إرجاع عملية الصرف للمدير.')
}

export async function executePayout(id: string, reference: string): Promise<Payout> {
  const { data } = await api.post<ApiResponse<Payout>>(`/payouts/${id}/execute`, {
    reference: reference.trim(),
  })
  return unwrapApiResponse(data, 'تعذر تنفيذ عملية الصرف.')
}

// Retries only the case-closure step of an executed final payout. The transfer is never repeated.
export async function reconcilePayoutClosure(id: string): Promise<Payout> {
  const { data } = await api.post<ApiResponse<Payout>>(`/payouts/${id}/reconcile-closure`)
  return unwrapApiResponse(data, 'تعذرت معالجة إغلاق الحالة بعد الصرف.')
}

export async function runAllocations(): Promise<AllocationRunResult> {
  const { data } = await api.post<ApiResponse<AllocationRunResult>>('/allocations/run')
  return unwrapApiResponse(data, 'تعذر تشغيل التوزيع التلقائي.')
}

export async function listAllocations(caseId?: string): Promise<AllocationItem[]> {
  const { data } = await api.get<ApiResponse<AllocationItem[]>>('/allocations', {
    params: caseId ? { caseId, page: 1, pageSize: 50 } : { page: 1, pageSize: 50 },
  })
  return unwrapApiResponse(data, 'تعذر تحميل سجل التخصيصات.')
}