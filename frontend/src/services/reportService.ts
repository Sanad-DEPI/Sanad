import type { ApiResponse } from '../types/api'
import type { DashboardSummary } from '../types/reports'
import { api } from './api'

/**
 * Loads the Manager dashboard. Both bounds are UTC; `fromUtc` is inclusive and `toUtc` is
 * exclusive. Omit both for the overall summary.
 */
export async function getDashboardSummary(
  fromUtc?: string,
  toUtc?: string,
): Promise<DashboardSummary> {
  const { data } = await api.get<ApiResponse<DashboardSummary>>('/reports/dashboard', {
    params: {
      from: fromUtc,
      to: toUtc,
    },
  })
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر تحميل إحصاءات لوحة التحكم.')
  }
  return data.data
}
