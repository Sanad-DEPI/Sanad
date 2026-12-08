import type { ApiResponse } from '../types/api'
import type { AuditLogRow } from '../types/reports'
import { api } from './api'

export interface AuditLogFilter {
  entityName?: string
  entityId?: string
  action?: string
  take?: number
  skip?: number
}

export async function listAuditLogs(filter: AuditLogFilter = {}): Promise<AuditLogRow[]> {
  const { data } = await api.get<ApiResponse<AuditLogRow[]>>('/admin/audit-logs', { params: filter })
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر تحميل سجل التدقيق.')
  }
  return data.data
}
